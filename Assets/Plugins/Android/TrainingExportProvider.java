package com.purrscan.training;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.*;

/** Read-only, grant-only access to explicitly exported ZIP files. */
public final class TrainingExportProvider extends ContentProvider {
    public boolean onCreate(){return true;}
    private File resolve(Uri uri) throws FileNotFoundException {
        try {
            if(!uri.getAuthority().equals(getContext().getPackageName()+".trainingexport") || uri.getPathSegments().size()!=1)throw new IOException();
            File root=new File(getContext().getCacheDir(),"training-exports").getCanonicalFile();
            File file=new File(root,uri.getLastPathSegment()).getCanonicalFile();
            if(!file.getParentFile().equals(root)||!file.getName().endsWith(".zip")||!file.isFile())throw new IOException();
            return file;
        }catch(Exception e){throw new FileNotFoundException("Export unavailable");}
    }
    public String getType(Uri uri){return "application/zip";}
    public Cursor query(Uri uri,String[] projection,String selection,String[] args,String sort){
        try {
            File file=resolve(uri);String[] columns=projection==null?new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE}:projection;
            MatrixCursor result=new MatrixCursor(columns,1);Object[] values=new Object[columns.length];
            for(int i=0;i<columns.length;i++)if(OpenableColumns.DISPLAY_NAME.equals(columns[i]))values[i]=file.getName();else if(OpenableColumns.SIZE.equals(columns[i]))values[i]=file.length();
            result.addRow(values);return result;
        }catch(FileNotFoundException e){return null;}
    }
    public ParcelFileDescriptor openFile(Uri uri,String mode) throws FileNotFoundException {
        if(!"r".equals(mode))throw new FileNotFoundException("Read only");
        return ParcelFileDescriptor.open(resolve(uri),ParcelFileDescriptor.MODE_READ_ONLY);
    }
    public Uri insert(Uri uri,ContentValues values){throw new UnsupportedOperationException("Read only");}
    public int update(Uri uri,ContentValues values,String selection,String[] args){throw new UnsupportedOperationException("Read only");}
    public int delete(Uri uri,String selection,String[] args){throw new UnsupportedOperationException("Read only");}
}
