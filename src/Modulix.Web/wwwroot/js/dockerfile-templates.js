(() => {
	document.addEventListener("click", async event => {
		if (!(event.target instanceof Element)) {
			return;
		}

		const trigger = event.target.closest("[data-template-content-url]");
		const dialog = trigger && document.getElementById(trigger.dataset.dialogOpen);
		const output = dialog?.querySelector("[data-template-content]");
		if (!output || output.dataset.loaded === "true") {
			return;
		}

		output.dataset.loaded = "true";
		output.setAttribute("aria-busy", "true");
		output.textContent = "Loading...";
		try {
			const response = await fetch(trigger.dataset.templateContentUrl, { headers: { Accept: "text/plain" } });
			const text = await response.text();
			if (!response.ok) {
				throw new Error(text || `HTTP ${response.status}`);
			}

			output.textContent = text;
		} catch (error) {
			output.dataset.loaded = "false";
			output.textContent = `The Dockerfile could not be loaded. ${error instanceof Error ? error.message : ""}`.trim();
		} finally {
			output.setAttribute("aria-busy", "false");
		}
	});
})();
