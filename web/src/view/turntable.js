// <turning-item>: a luxury in 3D, turning slowly, wherever a screen asks for one.
import { theCabinet } from '../scene/cabinet.js';
import { esc } from './html.js';

class TurningItem extends HTMLElement {
  connectedCallback() {
    // its size is only known once it is laid out
    requestAnimationFrame(() => {
      if (this.isConnected) theCabinet().show(JSON.parse(this.dataset.item), this);
    });
  }
}
customElements.define('turning-item', TurningItem);

export const turningItem = (item) => `<turning-item data-item="${esc(JSON.stringify(item))}"></turning-item>`;
export const itemPicture = (item) => `<img src="${theCabinet().picture(item)}" alt="">`;
