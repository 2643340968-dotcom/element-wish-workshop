mergeInto(LibraryManager.library, {
  WorkshopArrivalVisible: function() {
    var loader = document.getElementById('loading');
    return !document.hidden && (!loader || loader.hidden) ? 1 : 0;
  },
  WorkshopAnnounce: function(phase, partner, carbonForm, bonds, atlas, book, label, stageCue) {
    var status = document.getElementById('chapter-status');
    if (!status) return;
    status.dataset.phase = UTF8ToString(phase);
    status.dataset.partner = UTF8ToString(partner);
    status.dataset.carbonForm = UTF8ToString(carbonForm);
    status.dataset.bonds = String(bonds);
    status.dataset.atlas = String(atlas);
    status.dataset.book = UTF8ToString(book);
    var cue = UTF8ToString(stageCue);
    if (cue) status.dataset.stageCue = cue;
    else delete status.dataset.stageCue;
    var caption = UTF8ToString(label);
    if (status.textContent !== caption) status.textContent = caption;
  },
  WorkshopWishHotspot: function(x, y, hover) {
    var status = document.getElementById('chapter-status');
    if (!status) return;
    if (x >= 0) {
      status.dataset.wishX = x.toFixed(5);
      status.dataset.wishY = y.toFixed(5);
    } else {
      delete status.dataset.wishX;
      delete status.dataset.wishY;
    }
    var canvas = document.getElementById('unity-canvas');
    if (canvas) canvas.style.cursor = hover ? 'pointer' : '';
  }
});
