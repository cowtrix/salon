// A picture's dialog (PictureGrid.razor) is opened as a modal one, which markup cannot do.
export function show(dialog) {
    // It may have been closed again before this arrived.
    if (dialog?.isConnected && !dialog.open) {
        dialog.showModal();
    }
}
