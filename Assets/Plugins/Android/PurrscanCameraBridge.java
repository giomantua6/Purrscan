package com.purrscan.camera;

import android.app.Activity;
import android.content.Context;
import android.graphics.ImageFormat;
import android.graphics.Rect;
import android.hardware.camera2.*;
import android.hardware.camera2.params.StreamConfigurationMap;
import android.media.Image;
import android.media.ImageReader;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.SystemClock;
import android.util.Range;
import android.util.Size;
import java.nio.ByteBuffer;
import java.util.Collections;

/** One camera owner for both preview frames and torch. Never opens another camera for flash. */
public final class PurrscanCameraBridge {
    private final Activity activity;
    private final CameraManager manager;
    private final HandlerThread thread;
    private final Handler handler;
    private final Object frameLock = new Object();
    private CameraDevice device;
    private CameraCaptureSession session;
    private CaptureRequest.Builder request;
    private ImageReader reader;
    private String cameraId;
    private boolean opening, availabilityRegistered;
    private volatile boolean closed, ready, hasFlash, torchOn, torchPending, failed;
    private volatile int width, height, rotation;
    private volatile String message = "";
    private byte[] latestFrame;
    private long lastFrameAt;

    public PurrscanCameraBridge(Activity activity) {
        this.activity = activity;
        manager = (CameraManager) activity.getSystemService(Context.CAMERA_SERVICE);
        thread = new HandlerThread("Purrscan camera");
        thread.start();
        handler = new Handler(thread.getLooper());
    }

    public void start(final int targetWidth, final int targetHeight) {
        handler.post(() -> {
            if (closed) return;
            try {
                String[] ids = manager.getCameraIdList();
                if (ids.length == 0) throw new IllegalStateException("No camera available.");
                cameraId = ids[0];
                for (String id : ids) {
                    Integer facing = manager.getCameraCharacteristics(id).get(CameraCharacteristics.LENS_FACING);
                    if (facing != null && facing == CameraCharacteristics.LENS_FACING_BACK) { cameraId = id; break; }
                }
                CameraCharacteristics info = manager.getCameraCharacteristics(cameraId);
                hasFlash = Boolean.TRUE.equals(info.get(CameraCharacteristics.FLASH_INFO_AVAILABLE));
                Integer sensor = info.get(CameraCharacteristics.SENSOR_ORIENTATION);
                int display = activity.getWindowManager().getDefaultDisplay().getRotation() * 90;
                Integer facing = info.get(CameraCharacteristics.LENS_FACING);
                rotation = facing != null && facing == CameraCharacteristics.LENS_FACING_FRONT
                        ? ((sensor == null ? 0 : sensor) + display) % 360
                        : ((sensor == null ? 0 : sensor) - display + 360) % 360;
                StreamConfigurationMap map = info.get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP);
                Size[] sizes = map == null ? null : map.getOutputSizes(ImageFormat.YUV_420_888);
                if (sizes == null || sizes.length == 0) throw new IllegalStateException("Camera preview format unavailable.");
                Size selected = sizes[0];
                double best = Double.MAX_VALUE;
                for (Size size : sizes) {
                    double ratio = (double) size.getWidth() / size.getHeight();
                    double score = Math.abs(ratio - (double) targetWidth / targetHeight) * 10000
                            + Math.abs((double) size.getWidth() * size.getHeight() - targetWidth * targetHeight) / 1000;
                    if (size.getWidth() > 1920 || size.getHeight() > 1080) score += 100000;
                    if (score < best) { best = score; selected = size; }
                }
                width = selected.getWidth(); height = selected.getHeight();
                reader = ImageReader.newInstance(width, height, ImageFormat.YUV_420_888, 3);
                reader.setOnImageAvailableListener(this::readFrame, handler);
                // Wait for any previous preview owner to finish closing before opening this one.
                manager.registerAvailabilityCallback(availability, handler);
                availabilityRegistered = true;
            } catch (Exception e) { fail("Could not start camera: " + e.getMessage()); }
        });
    }

    private final CameraManager.AvailabilityCallback availability = new CameraManager.AvailabilityCallback() {
        @Override public void onCameraAvailable(String id) {
            if (closed || failed || opening || device != null || !id.equals(cameraId)) return;
            try { opening = true; manager.openCamera(cameraId, cameraState, handler); }
            catch (CameraAccessException e) {
                opening = false;
                if (e.getReason() != CameraAccessException.CAMERA_IN_USE
                        && e.getReason() != CameraAccessException.MAX_CAMERAS_IN_USE)
                    fail("Camera unavailable: " + e.getMessage());
            } catch (Exception e) { opening = false; fail("Camera unavailable: " + e.getMessage()); }
        }
    };

    private final CameraDevice.StateCallback cameraState = new CameraDevice.StateCallback() {
        @Override public void onOpened(CameraDevice camera) {
            opening = false;
            if (closed || failed) { camera.close(); thread.quitSafely(); return; }
            device = camera;
            try {
                request = camera.createCaptureRequest(CameraDevice.TEMPLATE_PREVIEW);
                request.addTarget(reader.getSurface());
                request.set(CaptureRequest.CONTROL_AE_MODE, CaptureRequest.CONTROL_AE_MODE_ON);
                request.set(CaptureRequest.FLASH_MODE, CaptureRequest.FLASH_MODE_OFF);
                CameraCharacteristics info = manager.getCameraCharacteristics(cameraId);
                int[] focusModes = info.get(CameraCharacteristics.CONTROL_AF_AVAILABLE_MODES);
                if (focusModes != null) for (int mode : focusModes)
                    if (mode == CaptureRequest.CONTROL_AF_MODE_CONTINUOUS_PICTURE) {
                        request.set(CaptureRequest.CONTROL_AF_MODE, mode); break;
                    }
                Range<Integer>[] ranges = info.get(CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES);
                Range<Integer> preferred = null;
                if (ranges != null) for (Range<Integer> range : ranges)
                    if (range.contains(15) && (preferred == null || range.getUpper() < preferred.getUpper())) preferred = range;
                if (preferred != null) request.set(CaptureRequest.CONTROL_AE_TARGET_FPS_RANGE, preferred);
                camera.createCaptureSession(Collections.singletonList(reader.getSurface()), sessionState, handler);
            } catch (Exception e) { fail("Could not configure preview: " + e.getMessage()); }
        }
        @Override public void onDisconnected(CameraDevice camera) { opening = false; camera.close(); if (!closed) fail("Camera disconnected. Return to Camera to retry."); else release(); }
        @Override public void onError(CameraDevice camera, int error) { opening = false; camera.close(); if (!closed) fail("Camera error " + error + ". Return to Camera to retry."); else release(); }
    };

    private final CameraCaptureSession.StateCallback sessionState = new CameraCaptureSession.StateCallback() {
        @Override public void onConfigured(CameraCaptureSession configured) {
            if (closed || failed) { configured.close(); return; }
            session = configured;
            try { session.setRepeatingRequest(request.build(), captureState, handler); ready = true; }
            catch (Exception e) { fail("Preview unavailable: " + e.getMessage()); }
        }
        @Override public void onConfigureFailed(CameraCaptureSession configured) { if (!closed) fail("Camera preview configuration failed."); }
    };

    private final CameraCaptureSession.CaptureCallback captureState = new CameraCaptureSession.CaptureCallback() {
        @Override public void onCaptureCompleted(CameraCaptureSession captureSession, CaptureRequest sent, TotalCaptureResult result) {
            if (closed) return;
            Integer mode = sent.get(CaptureRequest.FLASH_MODE);
            torchOn = hasFlash && mode != null && mode == CaptureRequest.FLASH_MODE_TORCH;
            Integer wanted = request.get(CaptureRequest.FLASH_MODE);
            if (mode != null && mode.equals(wanted)) torchPending = false;
        }
        @Override public void onCaptureFailed(CameraCaptureSession captureSession, CaptureRequest sent, CaptureFailure failure) {
            if (closed || !torchPending) return;
            restoreFlashOff("Flash is unavailable on this camera. Preview remains active.");
        }
    };

    public boolean setTorch(final boolean enabled) {
        if (closed || !ready || !hasFlash || torchPending) return false;
        torchPending = true;
        handler.post(() -> {
            if (closed || session == null || request == null) { torchPending = false; return; }
            try {
                request.set(CaptureRequest.FLASH_MODE, enabled ? CaptureRequest.FLASH_MODE_TORCH : CaptureRequest.FLASH_MODE_OFF);
                session.setRepeatingRequest(request.build(), captureState, handler);
            } catch (Exception e) { restoreFlashOff("Flash could not be changed: " + e.getMessage()); }
        });
        return true;
    }

    private void restoreFlashOff(String reason) {
        torchOn = false; torchPending = false; message = reason;
        if (closed || request == null || session == null) return;
        try {
            request.set(CaptureRequest.FLASH_MODE, CaptureRequest.FLASH_MODE_OFF);
            session.setRepeatingRequest(request.build(), captureState, handler);
        } catch (Exception ignored) { /* Never open a second camera to recover flash. */ }
    }

    private void readFrame(ImageReader source) {
        Image image = null;
        try {
            image = source.acquireLatestImage();
            if (image == null || closed) return;
            long now = SystemClock.elapsedRealtime();
            if (now - lastFrameAt < 65) return;
            synchronized (frameLock) { if (latestFrame != null) return; }
            Rect crop = image.getCropRect();
            if (crop.width() != width || crop.height() != height) throw new IllegalStateException("Unexpected preview crop.");
            Image.Plane[] planes = image.getPlanes();
            ByteBuffer y = planes[0].getBuffer(), u = planes[1].getBuffer(), v = planes[2].getBuffer();
            int yp = y.position(), up = u.position(), vp = v.position();
            byte[] rgba = new byte[width * height * 4];
            for (int row = 0; row < height; row++) {
                int sy = row + crop.top;
                int yi = yp + sy * planes[0].getRowStride() + crop.left * planes[0].getPixelStride();
                int ui = up + (sy / 2) * planes[1].getRowStride();
                int vi = vp + (sy / 2) * planes[2].getRowStride();
                int target = (height - 1 - row) * width * 4; // Unity textures use bottom-up rows.
                for (int col = 0; col < width; col++) {
                    int uvx = (col + crop.left) / 2;
                    int yy = Math.max(0, (y.get(yi + col * planes[0].getPixelStride()) & 255) - 16);
                    int uu = (u.get(ui + uvx * planes[1].getPixelStride()) & 255) - 128;
                    int vv = (v.get(vi + uvx * planes[2].getPixelStride()) & 255) - 128;
                    rgba[target++] = clamp((298 * yy + 409 * vv + 128) >> 8);
                    rgba[target++] = clamp((298 * yy - 100 * uu - 208 * vv + 128) >> 8);
                    rgba[target++] = clamp((298 * yy + 516 * uu + 128) >> 8);
                    rgba[target++] = (byte) 255;
                }
            }
            synchronized (frameLock) { if (!closed) latestFrame = rgba; }
            lastFrameAt = now;
        } catch (Exception e) { if (!closed) fail("Could not read camera frame: " + e.getMessage()); }
        finally { if (image != null) image.close(); }
    }
    private static byte clamp(int value) { return (byte) Math.max(0, Math.min(255, value)); }
    public byte[] takeFrame() { synchronized (frameLock) { byte[] result = latestFrame; latestFrame = null; return result; } }
    public boolean isReady() { return ready && !closed && !failed; }
    public boolean hasFlash() { return hasFlash; }
    public boolean isTorchOn() { return torchOn; }
    public boolean isTorchPending() { return torchPending; }
    public boolean hasFailed() { return failed; }
    public int getWidth() { return width; }
    public int getHeight() { return height; }
    public int getRotation() { return rotation; }
    public String takeMessage() { String result = message; message = ""; return result; }
    private void fail(String reason) { failed = true; ready = false; message = reason; release(); }
    public void stop() { closed = true; ready = false; torchOn = false; torchPending = false; handler.post(this::release); }
    private void release() {
        ready = false; torchOn = false; torchPending = false;
        if (availabilityRegistered) { manager.unregisterAvailabilityCallback(availability); availabilityRegistered = false; }
        if (session != null) { session.close(); session = null; }
        if (device != null) { device.close(); device = null; }
        if (reader != null) { reader.close(); reader = null; }
        synchronized (frameLock) { latestFrame = null; }
        // A pending onOpened must still run so it can close the device during navigation/pause.
        if (!opening) thread.quitSafely();
    }
}
