// ==UserScript==
// @name         AcFun云表情
// @namespace    http://tampermonkey.net/
// @version      0.1.1
// @description  AcFun 直播间“云表情”社区企划
// @author       AcfunCloudEmojiCommunity
// @match        https://live.acfun.cn/*
// @grant        GM_xmlhttpRequest
// @updateURL    https://github.com/MiegoLive/AcfunCloudEmoji/raw/main/userscripts/acfuncloudemoji.user.js
// @downloadURL  https://github.com/MiegoLive/AcfunCloudEmoji/raw/main/userscripts/acfuncloudemoji.user.js
// ==/UserScript==

const ARTICLE_URL = 'https://www.acfun.cn/a/';

const UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) '
  + 'AppleWebKit/537.36 (KHTML, like Gecko) '
  + 'Chrome/126.0.0.0 Safari/537.36';

function httpGet(url) {
  return new Promise((resolve, reject) => {
    GM_xmlhttpRequest({
      method: 'GET',
      url,
      headers: { 'User-Agent': UA },
      onload: (resp) => resolve(resp.responseText),
      onerror: reject
    });
  });
}

async function getEmotionsJson(uid) {
  if (!uid || uid.trim() === '') {
    throw new Error('uid 不能为空');
  }

  // 1. 找文章 id
  const timestamp = new Date().getTime();
  const reqId = 1;
  const pageSize = 100;
  const articleListUrl = `https://www.acfun.cn/u/${uid}?quickViewId=ac-space-article-list&ajaxpipe=1&type=article&order=newest&page=1&pageSize=${pageSize}&t=${timestamp}&reqId=${reqId}`;
  let articleListJsonString = await httpGet(articleListUrl);
  // 去除末尾的注释 /* ... */
  articleListJsonString = articleListJsonString.replace(/\/\*.*?\*\//g, '');
  const articleListJson = JSON.parse(articleListJsonString);
  const htmlString = articleListJson.html;
  if (!htmlString) return buildJson(uid, {});
  const m = htmlString.match(/<a[^>]*\shref="\/a\/(ac\d+)"[^>]*title=['"][^'"]*直播间表情/);
  if (!m) return buildJson(uid, {});
  const acId = m[1];

  // 2. 拿文章正文
  const articleHtml = await httpGet(`${ARTICLE_URL}${acId}`);

  // 2.1 提取 content
  const contentMatch = articleHtml.match(/"content":\s?"((?:\\.|(?!")[^\\])*)"/);
  if (!contentMatch) return buildJson(uid, {});
  let rawContent = contentMatch[1];
  // 移除 p span 等标签干扰
  const content = rawContent.replace(/<(?!img\b)[^>]+>/g, '');

  // 3. 收集 [name] -> url
  const emotions = {};
  const pattern = /\[(.*?)\].*?<img[^>]*\s+src=\\["']([^"']+)\\["']/gs;
  let match;
  while ((match = pattern.exec(content)) !== null) {
    const name = match[1];
    const url = match[2].replace(/&amp;/g, '&');
    emotions[`[${name}]`] = url;
  }

  return buildJson(uid, emotions);
}

function buildJson(uid, emotions) {
  const now = new Date();
  const root = {
    uid,
    time: now.toISOString(),            // yyyy-MM-ddTHH:mm:ssZ
    timestamp: Math.floor(now.getTime() / 1000),
    emotions
  };
  return JSON.stringify(root, null, 2);
}

(async function () {
  'use strict';

  const uid = location.pathname.match(/\/live\/(\d+)/)?.[1] || '';
  if (!uid) return;

  const STORAGE_KEY = `cloud_emoji_${uid}`;

  let currentEmotions = {};
  let $panel;

  /**
   * 创建单个表情图片元素。
   * @returns {HTMLImageElement}
   */
  function createEmojiImage(kw, url) {
    const img = document.createElement('img');
    img.src = url;
    img.title = kw;
    img.dataset.keyword = kw;
    img.style.cssText = 'width:48px; height:48px; margin:2px; cursor:pointer;';
    img.onclick = () => sendEmoji(kw);
    return img;
  }

  /**
   * 将表情发送到聊天输入框。
   */
  function sendEmoji(kw) {
    const $input = document.querySelector('textarea.danmaku-input');
    const $sendBtn = document.querySelector('.wrap-bottom-area > .send-btn');
    if (!$input || !$sendBtn) return;

    const old = $input.value;
    $input.value = kw;
    $input.dispatchEvent(new Event('input', { bubbles: true }));
    $sendBtn.click();
    requestAnimationFrame(() => { $input.value = old; });
    $panel.style.display = 'none';
  }

  /**
   * 比较新表情与当前表情，并通过添加、移除或更新图片来更新面板。
   * @param {object} newEmotions - 要显示的新表情对象。
   */
  function updateEmojiPanel(newEmotions) {
    if (!$panel) {
      const sendTips = document.querySelector('.send-tips');
      if (!sendTips) return;

      const $btn = document.createElement('button');
      $btn.id = 'custom-emoji-btn';
      $btn.textContent = '表情';
      $btn.style.marginLeft = '6px';
      sendTips.parentNode.insertBefore($btn, sendTips);

      $panel = document.createElement('div');
      $panel.id = 'custom-emoji-panel';
      $panel.style.cssText = 'position:absolute; bottom:40px; left:0; z-index:9999; background:#fff; border:1px solid #ccc; padding:6px; display:none; max-height: 200px; overflow-y: auto;';
      sendTips.parentNode.style.position = 'relative';
      sendTips.parentNode.appendChild($panel);

      $btn.onclick = () => { $panel.style.display = $panel.style.display === 'none' ? 'block' : 'none'; };
    }

    const oldKeywords = new Set(Object.keys(currentEmotions));
    const newKeywords = new Set(Object.keys(newEmotions));

    // A) 处理移除：找到并移除不再存在于新列表中的表情。
    for (const kw of oldKeywords) {
      if (!newKeywords.has(kw)) {
        const imgToRemove = $panel.querySelector(`img[data-keyword="${kw}"]`);
        imgToRemove?.remove();
      }
    }

    // B) 处理添加和更新：遍历新列表。
    for (const kw of newKeywords) {
      if (!oldKeywords.has(kw)) {
        // 这是一个全新的表情，因此添加它。
        const imgToAdd = createEmojiImage(kw, newEmotions[kw]);
        $panel.appendChild(imgToAdd);
      } else {
        // 表情已存在，因此检查其 URL 是否发生了变化。
        if (currentEmotions[kw] !== newEmotions[kw]) {
          const imgToUpdate = $panel.querySelector(`img[data-keyword="${kw}"]`);
          if (imgToUpdate) {
            // 仅更新现有图片的 source 属性。
            imgToUpdate.src = newEmotions[kw];
          }
        }
      }
    }

    currentEmotions = newEmotions;
  }

  function initializeDanmakuObserver() {
    const $screen = document.querySelector('.danmaku-screen');
    if (!$screen) return;

    let nodeQueue = new Set(); // 使用 Set 自动处理重复项
    let isProcessingScheduled = false;

    // 此函数将处理整个节点队列
    function processNodeQueue() {
      nodeQueue.forEach(node => {
        // 只关心文本节点
        if (node.nodeType === Node.TEXT_NODE) {
          const text = node.nodeValue.trim();

          // 检查文本内容是否与关键字完全匹配
          if (currentEmotions[text]) {
            const img = new Image();
            img.src = currentEmotions[text];
            img.style.cssText = 'height:1.4em; vertical-align:text-bottom;';

            // 用图片元素替换文本节点
            node.parentNode.replaceChild(img, node);
          }
        }
      });

      nodeQueue.clear();
      isProcessingScheduled = false;
    }

    const mo = new MutationObserver(mutations => {
      // 将所有新增节点添加到队列
      for (const mutation of mutations) {
        for (const node of mutation.addedNodes) {
          // 只关心添加到聊天中的元素节点
          if (node.nodeType === Node.ELEMENT_NODE) {
            nodeQueue.add(node);
          }
        }
      }

      // 如果有节点需要处理且尚未安排处理...
      if (nodeQueue.size > 0 && !isProcessingScheduled) {
        isProcessingScheduled = true;
        // 安排在下一帧处理
        requestAnimationFrame(processNodeQueue);
      }
    });

    mo.observe($screen, { childList: true, subtree: true });
  }

  /**
   * 获取最新的表情 JSON，更新缓存，并在需要时触发 UI 更新。
   */
  async function fetchAndUpdate() {
    try {
      const cloudEmojiString = await getEmotionsJson(uid);
      const currentCache = localStorage.getItem(STORAGE_KEY);

      if (cloudEmojiString !== currentCache) {
        localStorage.setItem(STORAGE_KEY, cloudEmojiString);
        console.log('表情缓存已更新，uid:', uid);

        const newEmoji = JSON.parse(cloudEmojiString);
        updateEmojiPanel(newEmoji.emotions);
      }
    } catch (error) {
      console.error('获取或更新表情缓存失败:', error);
    }
  }

  initializeDanmakuObserver();
  const cachedEmojiString = localStorage.getItem(STORAGE_KEY);

  if (cachedEmojiString) {
    console.log('从缓存加载表情，uid:', uid);
    const cachedEmoji = JSON.parse(cachedEmojiString);
    updateEmojiPanel(cachedEmoji.emotions);
    fetchAndUpdate(); // 后台检查更新
  } else {
    console.log('首次获取表情，uid:', uid);
    try {
      const cloudEmojiString = await getEmotionsJson(uid);
      localStorage.setItem(STORAGE_KEY, cloudEmojiString);
      const cloudEmoji = JSON.parse(cloudEmojiString);
      updateEmojiPanel(cloudEmoji.emotions);
    } catch (error) {
      console.error('首次获取表情失败:', error);
    }
  }
})();