// A custom element owns the observer across SSR, hydration and client navigation.
class ApiScroll extends HTMLElement {
    #table;
    #observer = new ResizeObserver(() => this.#update());

    connectedCallback() {
        this.#observer.observe(this);
    }

    disconnectedCallback() {
        this.#observer.disconnect();
        this.#table = null;
    }

    static observedAttributes = ['data-label'];

    attributeChangedCallback() {
        if (this.isConnected) this.#update();
    }

    #update() {
        // Blazor can append the table after the custom element connects.
        if (!this.#table && this.firstElementChild) {
            this.#table = this.firstElementChild;
            this.#observer.observe(this.#table);
        }
        if (this.scrollWidth > this.clientWidth) {
            this.tabIndex = 0;
            this.setAttribute('role', 'region');
            this.setAttribute('aria-label', this.dataset.label);
        } else {
            this.removeAttribute('tabindex');
            this.removeAttribute('role');
            this.removeAttribute('aria-label');
        }
    }
}

function registerApiScroll() {
    if (!customElements.get('omni-api-scroll')) customElements.define('omni-api-scroll', ApiScroll);
}

export { registerApiScroll as afterStarted, registerApiScroll as afterWebStarted };
