export function downloadFile(content: Blob, name: string) {
  const url = URL.createObjectURL(content);
  const link = document.createElement("a");
  link.href = url;
  link.download = name;
  link.click();
  // The browser may still be reading the content right after the click
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
