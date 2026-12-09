chrome.runtime.onInstalled.addListener(() => {
  chrome.contextMenus.removeAll(() => {
    chrome.contextMenus.create({
      id: 'flip-selection',
      title: 'شقلبها: عربي ⇄ English',
      contexts: ['selection', 'editable']
    });
  });
});

async function flipInTab(tabId) {
  if (!tabId) return;
  try {
    await chrome.tabs.sendMessage(tabId, { type: 'flip-selection' });
  } catch (e) {
    // The page was open before the extension was installed: inject, then retry.
    try {
      await chrome.scripting.executeScript({
        target: { tabId, allFrames: true },
        files: ['converter.js', 'content.js']
      });
      await chrome.tabs.sendMessage(tabId, { type: 'flip-selection' });
    } catch (err) { /* chrome:// pages, the Web Store, etc. cannot be modified */ }
  }
}

chrome.contextMenus.onClicked.addListener((info, tab) => {
  if (info.menuItemId === 'flip-selection') flipInTab(tab && tab.id);
});

// Optional browser-level shortcut: the user can assign it at chrome://extensions/shortcuts
chrome.commands.onCommand.addListener(async (command) => {
  if (command !== 'flip-selection') return;
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  flipInTab(tab && tab.id);
});
