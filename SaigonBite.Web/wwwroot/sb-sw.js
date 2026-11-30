/* SaigonBite PWA service worker — caches static assets; pages stay network-first so auth stays fresh. */
'use strict';

var CACHE_VERSION = 'sb-v5';
var SHELL_CACHE = 'sb-shell-' + CACHE_VERSION;
var PRECACHE = [
  '/offline.html',
  '/css/site.css',
  '/js/site.js',
  '/lib/bootstrap/dist/css/bootstrap.min.css',
  '/lib/bootstrap/dist/js/bootstrap.bundle.min.js',
  '/lib/jquery/dist/jquery.min.js',
  '/icons/icon-192.png',
  '/icons/icon-512.png',
  '/favicon.ico'
];

self.addEventListener('install', function (event) {
  event.waitUntil(
    caches.open(SHELL_CACHE).then(function (cache) {
      return Promise.all(PRECACHE.map(function (url) {
        return cache.add(url).catch(function () { /* one missing asset must not break install */ });
      }));
    }).then(function () { return self.skipWaiting(); })
  );
});

self.addEventListener('activate', function (event) {
  event.waitUntil(
  caches.keys().then(function (keys) {
    return Promise.all(keys.filter(function (k) {
      return k.startsWith('sb-shell-') && k !== SHELL_CACHE;
    }).map(function (k) { return caches.delete(k); }));
  }).then(function () { return self.clients.claim(); })
  );
});

function isStaticAsset(url) {
  var p = url.pathname;
  return p.startsWith('/css/') || p.startsWith('/js/') || p.startsWith('/icons/') ||
    p.startsWith('/images/') || p.startsWith('/lib/') || p === '/favicon.ico' ||
    p.endsWith('.webmanifest');
}

function cacheFirst(request) {
  return caches.match(request).then(function (cached) {
    if (cached) return cached;
    return fetch(request).then(function (response) {
      if (!response || response.status !== 200 || response.type !== 'basic') return response;
      var copy = response.clone();
      caches.open(SHELL_CACHE).then(function (cache) { cache.put(request, copy); });
      return response;
    });
  });
}

function networkFirstNavigation(request) {
  return fetch(request).then(function (response) {
    return response;
  }).catch(function () {
    return caches.match('/offline.html');
  });
}

self.addEventListener('fetch', function (event) {
  if (event.request.method !== 'GET') return;
  var url = new URL(event.request.url);
  if (url.origin !== self.location.origin) return;

  if (event.request.mode === 'navigate') {
    event.respondWith(networkFirstNavigation(event.request));
    return;
  }

  if (isStaticAsset(url)) {
    event.respondWith(cacheFirst(event.request));
  }
});