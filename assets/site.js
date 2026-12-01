for (const button of document.querySelectorAll("[data-copy]")) {
  const target = document.getElementById(button.dataset.copy);
  const idleLabel = button.textContent;
  let reset;

  button.addEventListener("click", async () => {
    clearTimeout(reset);

    try {
      await navigator.clipboard.writeText((button.dataset.copy === "result-output" ? target.innerText : target.textContent).trim());
      button.textContent = "Copied";
    } catch {
      const range = document.createRange();
      range.selectNodeContents(target);
      const selection = window.getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
      button.textContent = "Selected";
    }

    reset = setTimeout(() => { button.textContent = idleLabel; }, 1800);
  });
}
