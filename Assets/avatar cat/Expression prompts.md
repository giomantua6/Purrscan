# Cat expression assets

Created with the built-in image generation tool, using each cat's original idle PNG as the edit target. Original idle images remain unchanged. Normal is a copy of idle. Each cat has ten named expression PNGs, plus its original idle PNG.

## Shared prompt

Create one individual expression sprite for Unity 2D from the supplied cat idle avatar. Change facial features to the expression below. Preserve the same cat identity, fur colors and markings, eye color, collar if present, thick dark outline, softly shaded cartoon style, original full body pose, silhouette, head position, paws, tail, framing, and proportions. Transparent alpha background. No text, props, ground, or grid. Entire cat uncropped. Preserve original canvas dimensions and placement as closely as possible.

## Expression directions

+- **talking:** mouth visibly open mid-speech with small pink tongue, attentive friendly eyes.
- **happy:** eyes closed in upward happy crescents and a warm closed-mouth smile.
- **sad:** drooping eyelids, worried raised inner brows and small downturned mouth; gently disappointed, not crying.
- **angry:** lowered inward angled brows, narrowed eyes and a tiny pout; cute playful annoyance, not threatening.
- **excited:** wide sparkling eyes, raised brows and a broad open delighted smile; clearly more energetic than happy.
- **sleepy:** eyes fully closed with relaxed downward lids, relaxed little mouth; peacefully drowsy.
- **surprised:** very wide round eyes, raised brows and a small round O-shaped open mouth.
- **curious:** one brow raised and attentive eyes looking slightly upward to one side, small inquisitive mouth.
- **loving:** soft half-closed affectionate eyes, warm gentle smile and subtle pink cheek blush; no floating hearts.

Snow Sleepy was regenerated to remove a background halo: peacefully closed downward eyelids, relaxed mouth, clean transparent alpha outside the original outline, no glow, haze, shadow, or pale halo.

## Use

Files are static expressions, not animated clips. Name pattern: `<cat>/<cat> <expression>.png`. Each PNG is 1254 by 1254 pixels. Select Sprite (2D and UI) as the Unity texture type when assigning these to an Image component. Expression switching must be wired into the companion system separately.
