// Shows the file that was chosen in a file input, without uploading it.
export function show(input, image) {
  const file = input.files[0];
  if (!file) return;

  const url = URL.createObjectURL(file);
  image.onload = image.onerror = () => URL.revokeObjectURL(url);
  image.src = url;
}
