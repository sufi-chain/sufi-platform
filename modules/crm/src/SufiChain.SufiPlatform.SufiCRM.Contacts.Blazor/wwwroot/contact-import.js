// Reads the chosen CSV in the browser. Blazor InputFile streams the bytes back
// through a second circuit call that never completes while the change handler
// is still running, so the dialog receives the text in this call instead.
export function bind(input, dotNet, maxBytes) {
  input.addEventListener("change", async () => {
    const file = input.files && input.files[0];
    if (!file) {
      return;
    }

    if (file.size > maxBytes) {
      await dotNet.invokeMethodAsync("OnCsvChosen", file.name, "", file.size);
      return;
    }

    const text = await file.text();
    await dotNet.invokeMethodAsync("OnCsvChosen", file.name, text, file.size);
  });
}
