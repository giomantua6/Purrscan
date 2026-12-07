public static class PurrscanCompanionGuide
{
    public static string[] Tips(PurrscanRoutes.Page page)
    {
        switch(page)
        {
            case PurrscanRoutes.Page.CatDex:return new[]{
                "This is your CatDex! Explore breeds and your discoveries.",
                "Tap a breed to learn its traits and see your saved photos.",
                "Confirm a camera scan to unlock a breed. Gallery photos don't unlock it."};
            case PurrscanRoutes.Page.Camera:return new[]{
                "Let's scan! Keep one cat clearly in frame, then tap capture.",
                "Good light and a clear face help. Give your cat some space!",
                "Results are model guesses. Check them before you confirm.",
                "A confirmed camera capture can unlock a CatDex discovery."};
            case PurrscanRoutes.Page.Upload:return new[]{
                "Choose a cat photo from your gallery to explore possible breeds.",
                "Use a clear photo with one cat and good lighting.",
                "Gallery results help you explore. They don't unlock CatDex breeds."};
            case PurrscanRoutes.Page.History:return new[]{
                "History holds your saved scans on this device.",
                "Tap a saved scan to revisit its photo and results.",
                "No scans yet? Try Camera, then confirm your result.",
                "You can control saved history in Settings."};
            case PurrscanRoutes.Page.Settings:return new[]{
                "Settings makes Purrscan feel like yours. Scroll to explore!",
                "Change appearance, text size, or reduce motion for a calmer view.",
                "Companion follows you lets me join you on other pages.",
                "Companion sounds needs Sound effects switched on too.",
                "Help improve recognition lets you save labelled training photos."};
            case PurrscanRoutes.Page.Companion:return new[]{
                "This is our hangout! Tap me gently for a little head scratch.",
                "Double-tap me to dance. Play cycles through my reactions!",
                "Feed fills my tummy. Sleep restores my energy. Wake ends my nap.",
                "Switch Cat lets you choose from six friends. Each has its own care progress.",
                "Hold me to nap, or swipe to play. I like a moment between games!"};
            default:return new[]{
                "Welcome Home! Scan a cat or explore a photo from your gallery.",
                "CatDex teaches you about breeds. History revisits saved scans.",
                "Tap me for another tip. Drag me aside if I'm in your way!",
                "Visit Companion to feed, pet, and play with your chosen cat."};
        }
    }
}
