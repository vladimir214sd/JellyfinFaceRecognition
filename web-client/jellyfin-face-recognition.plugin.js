(function () {
    'use strict';

    var PLUGIN_ID = 'f716b3d7-3a13-44d9-81af-93c1b41dc4f7';
    var TICKS_PER_SECOND = 10000000;
    var DEFAULT_REQUEST_TIMEOUT_MS = 30000;

    if (window.__jellyfinFaceRecognitionOverlayLoaded) {
        return;
    }

    window.__jellyfinFaceRecognitionOverlayLoaded = true;

    function firstFunctionResult(candidates) {
        for (var i = 0; i < candidates.length; i += 1) {
            try {
                var value = candidates[i]();
                if (value !== undefined && value !== null) {
                    return value;
                }
            } catch (_) {
            }
        }

        return null;
    }

    function asArray(value) {
        return value ? Array.prototype.slice.call(value) : [];
    }

    function normalizeGuid(value) {
        if (!value || typeof value !== 'string') {
            return null;
        }

        var trimmed = value.trim();
        if (/^[0-9a-f]{32}$/i.test(trimmed)) {
            return [
                trimmed.slice(0, 8),
                trimmed.slice(8, 12),
                trimmed.slice(12, 16),
                trimmed.slice(16, 20),
                trimmed.slice(20)
            ].join('-');
        }

        return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(trimmed) ? trimmed : null;
    }

    function compactGuid(value) {
        var guid = normalizeGuid(String(value || ''));
        return guid ? guid.replace(/-/g, '') : null;
    }

    function positiveNumber(value) {
        var number = Number(value);
        return Number.isFinite(number) && number >= 0 ? number : null;
    }

    function normalizeTicks(value, currentTime) {
        var number = Number(value);
        if (Number.isFinite(number) && number >= 0) {
            return number > 1000000 ? Math.round(number) : Math.round(number * TICKS_PER_SECOND);
        }

        var seconds = positiveNumber(currentTime);
        return seconds === null ? null : Math.round(seconds * TICKS_PER_SECOND);
    }

    function getApiUrl(path) {
        var cleanPath = String(path || '').replace(/^\/+/, '');
        if (window.ApiClient && typeof window.ApiClient.getUrl === 'function') {
            return window.ApiClient.getUrl(cleanPath);
        }

        return '/' + cleanPath;
    }

    function getAuthHeaders() {
        var headers = {
            'Content-Type': 'application/json'
        };
        var token = firstFunctionResult([
            function () { return window.ApiClient && typeof window.ApiClient.accessToken === 'function' ? window.ApiClient.accessToken() : null; },
            function () { return window.ApiClient && window.ApiClient._serverInfo ? window.ApiClient._serverInfo.AccessToken : null; },
            function () { return window.ApiClient && window.ApiClient.serverInfo ? window.ApiClient.serverInfo.AccessToken : null; }
        ]);

        if (token) {
            headers['X-Emby-Token'] = token;
        }

        return headers;
    }

    function getActiveVideo() {
        var videos = asArray(document.querySelectorAll('video'));
        var best = null;
        var bestArea = 0;

        videos.forEach(function (video) {
            var rect = video.getBoundingClientRect();
            var style = window.getComputedStyle(video);
            var area = Math.max(0, rect.width) * Math.max(0, rect.height);
            if (area > bestArea && rect.width > 1 && rect.height > 1 && style.display !== 'none' && style.visibility !== 'hidden') {
                best = video;
                bestArea = area;
            }
        });

        return best;
    }

    function parsePlaybackUrl(video) {
        var source = video ? (video.currentSrc || video.src || '') : '';
        if (!source) {
            return {};
        }

        var result = {};
        var idMatch = source.match(/\/Videos\/([0-9a-f-]{32,36})\//i) || source.match(/[?&]VideoId=([0-9a-f-]{32,36})/i);
        if (idMatch) {
            result.itemId = normalizeGuid(idMatch[1]);
        }

        try {
            var url = new URL(source, window.location.href);
            result.mediaSourceId = url.searchParams.get('MediaSourceId') || url.searchParams.get('mediaSourceId');
        } catch (_) {
        }

        return result;
    }

    function getPlaybackContext(video) {
        var playbackManager = window.playbackManager || window.PlaybackManager;
        var player = firstFunctionResult([
            function () { return playbackManager && playbackManager.getCurrentPlayer ? playbackManager.getCurrentPlayer() : null; },
            function () { return playbackManager && playbackManager.currentPlayer ? playbackManager.currentPlayer() : null; }
        ]);
        var playerInfo = firstFunctionResult([
            function () { return playbackManager && playbackManager.getPlayerInfo ? playbackManager.getPlayerInfo() : null; },
            function () { return playbackManager && playbackManager.getPlayerState ? playbackManager.getPlayerState() : null; }
        ]) || {};
        var playState = playerInfo.PlayState || playerInfo.playState || {};
        var item = firstFunctionResult([
            function () { return playbackManager && playbackManager.currentItem ? playbackManager.currentItem(player) : null; },
            function () { return playbackManager && playbackManager.currentItem ? playbackManager.currentItem() : null; },
            function () { return playbackManager && playbackManager.getCurrentItem ? playbackManager.getCurrentItem() : null; },
            function () { return playerInfo.NowPlayingItem || playerInfo.nowPlayingItem || playerInfo.Item || playerInfo.item; }
        ]) || {};
        var mediaSource = firstFunctionResult([
            function () { return playbackManager && playbackManager.currentMediaSource ? playbackManager.currentMediaSource(player) : null; },
            function () { return playbackManager && playbackManager.currentMediaSource ? playbackManager.currentMediaSource() : null; },
            function () { return playerInfo.MediaSource || playerInfo.mediaSource; }
        ]) || {};
        var urlContext = parsePlaybackUrl(video);
        var itemId = normalizeGuid(urlContext.itemId || item.Id || item.id || item.ItemId || item.itemId || playerInfo.ItemId || playerInfo.itemId);
        var mediaSourceId = urlContext.mediaSourceId
            || item.MediaSourceId
            || item.mediaSourceId
            || playerInfo.MediaSourceId
            || playerInfo.mediaSourceId
            || mediaSource.Id
            || mediaSource.id
            || compactGuid(itemId);
        var positionTicks = normalizeTicks(
            video ? video.currentTime : (playState.PositionTicks || playState.positionTicks || playerInfo.PositionTicks || playerInfo.positionTicks),
            video ? video.currentTime : null);

        return {
            itemId: itemId,
            mediaSourceId: mediaSourceId || '',
            positionTicks: positionTicks
        };
    }

    function normalizeResponse(value) {
        if (!value) {
            return null;
        }

        if (typeof value === 'string') {
            try {
                return JSON.parse(value);
            } catch (_) {
                return { status: 'error', statusMessage: value };
            }
        }

        return value;
    }

    function apiPostJson(path, payload, timeoutMs) {
        var url = getApiUrl(path);
        if (window.ApiClient && typeof window.ApiClient.ajax === 'function') {
            return window.ApiClient.ajax({
                type: 'POST',
                url: url,
                data: JSON.stringify(payload),
                contentType: 'application/json'
            }).then(normalizeResponse);
        }

        var controller = typeof AbortController !== 'undefined' ? new AbortController() : null;
        var timeout = controller ? window.setTimeout(function () {
            controller.abort();
        }, timeoutMs || DEFAULT_REQUEST_TIMEOUT_MS) : null;

        return fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: getAuthHeaders(),
            body: JSON.stringify(payload),
            signal: controller ? controller.signal : undefined
        }).then(function (response) {
            return response.text().then(function (text) {
                var parsed = normalizeResponse(text);
                if (!response.ok) {
                    throw new Error(parsed && parsed.statusMessage ? parsed.statusMessage : 'HTTP ' + response.status);
                }

                return parsed;
            });
        }).finally(function () {
            if (timeout) {
                window.clearTimeout(timeout);
            }
        });
    }

    function stringifyDebug(debug) {
        if (!debug) {
            return '';
        }

        try {
            var text = JSON.stringify(debug);
            return text.length > 900 ? text.slice(0, 900) + '...' : text;
        } catch (_) {
            return String(debug);
        }
    }

    function getStatusText(response) {
        var status = (response && (response.status || response.Status)) || 'error';
        var message = (response && (response.statusMessage || response.StatusMessage)) || '';

        if (status === 'recognized') {
            return {
                title: response.name || response.Name || 'Actor recognized',
                subtitle: response.role || response.Role || 'Recognized in this frame',
                imageUrl: response.imageUrl || response.ImageUrl || ''
            };
        }

        if (status === 'no_match') {
            return {
                title: 'No actor found',
                subtitle: message || 'Try pausing on another frame',
                imageUrl: ''
            };
        }

        return {
            title: 'Recognition failed',
            subtitle: message || 'Check plugin debug logs',
            imageUrl: ''
        };
    }

    function FaceRecognitionOverlay() {
        if (window.__jellyfinFaceRecognitionOverlayInstance) {
            return window.__jellyfinFaceRecognitionOverlayInstance;
        }

        this.overlay = null;
        this.panel = null;
        this.card = null;
        this.cover = null;
        this.coverImage = null;
        this.title = null;
        this.role = null;
        this.debug = null;
        this.currentVideo = null;
        this.isBusy = false;
        this.lastPauseAt = 0;
        this.cache = {};
        this.settings = {
            showDebugInfo: false,
            pauseDebounceMs: 2500,
            cacheWindowSeconds: 10,
            requestTimeoutMs: DEFAULT_REQUEST_TIMEOUT_MS
        };

        this.ensureOverlay = this.ensureOverlay.bind(this);
        this.handlePause = this.handlePause.bind(this);
        this.handlePlay = this.handlePlay.bind(this);
        this.handleVideoChange = this.handleVideoChange.bind(this);
        this.stopOverlayEvent = this.stopOverlayEvent.bind(this);

        this.injectStyles();
        this.refreshSettings();
        this.observer = new MutationObserver(this.ensureOverlay);
        this.observer.observe(document.documentElement || document.body, { childList: true, subtree: true });
        this.interval = window.setInterval(this.ensureOverlay, 1000);
        this.ensureOverlay();
        window.__jellyfinFaceRecognitionOverlayInstance = this;
    }

    FaceRecognitionOverlay.prototype.injectStyles = function () {
        if (document.getElementById('jfrFaceRecognitionStyles')) {
            return;
        }

        var style = document.createElement('style');
        style.id = 'jfrFaceRecognitionStyles';
        style.textContent = [
            '.jfrFaceOverlay{position:fixed;top:calc(env(safe-area-inset-top,0px) + 16px);left:calc(env(safe-area-inset-left,0px) + 16px);z-index:99999;display:flex;flex-direction:column;align-items:flex-start;gap:8px;max-width:min(430px,calc(100vw - 32px));pointer-events:none;font-family:inherit;color:#fff;}',
            '.jfrFacePanel{pointer-events:auto;width:min(412px,calc(100vw - 32px));text-shadow:0 1px 2px rgba(0,0,0,.4);}',
            '.jfrFacePanel.is-hidden{display:none;}',
            '.jfrFaceHeading{margin:0 0 9px 0;font-size:18px;font-weight:700;line-height:1.2;color:#fff;}',
            '.jfrFaceCard{border-radius:8px;background:rgba(24,24,24,.88);box-shadow:0 14px 42px rgba(0,0,0,.42);padding:18px 20px 16px;backdrop-filter:blur(18px);-webkit-backdrop-filter:blur(18px);}',
            '.jfrFaceMain{display:grid;grid-template-columns:58px minmax(0,1fr);gap:14px;align-items:center;}',
            '.jfrFaceCover{width:58px;height:58px;border-radius:6px;background:linear-gradient(135deg,rgba(255,255,255,.18),rgba(255,255,255,.06));display:flex;align-items:center;justify-content:center;overflow:hidden;box-shadow:inset 0 0 0 1px rgba(255,255,255,.08);}',
            '.jfrFaceCover img{width:100%;height:100%;object-fit:cover;display:none;}',
            '.jfrFaceCover.has-image img{display:block;}',
            '.jfrFaceCover.has-image .jfrFaceIcon{display:none;}',
            '.jfrFaceIcon{width:28px;height:28px;color:rgba(255,255,255,.72);}',
            '.jfrFaceName{font-size:20px;font-weight:800;line-height:1.15;color:#fff;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;user-select:text;-webkit-user-select:text;}',
            '.jfrFaceRole{margin-top:6px;font-size:16px;line-height:1.2;color:rgba(255,255,255,.72);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;user-select:text;-webkit-user-select:text;}',
            '.jfrFacePanel.is-status .jfrFaceName{font-size:17px;font-weight:750;}',
            '.jfrFacePanel.is-status .jfrFaceRole{font-size:13px;}',
            '.jfrFaceDebug{pointer-events:auto;margin-top:7px;min-height:24px;max-width:100%;padding:6px 8px;border-radius:7px;background:rgba(20,20,20,.55);color:rgba(255,255,255,.82);font-size:11px;line-height:1.2;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;cursor:text;user-select:text;-webkit-user-select:text;}',
            '.jfrFaceDebug:empty{display:none;}',
            '.jfrFaceBusy .jfrFaceIcon{animation:jfrFacePulse 1.1s ease-in-out infinite;}',
            '@keyframes jfrFacePulse{0%,100%{transform:scale(1);opacity:1;}50%{transform:scale(.9);opacity:.72;}}',
            '@media (max-width:760px) and (pointer:coarse){.jfrFaceOverlay{top:8px;left:8px;gap:4px;max-width:min(216px,calc(100vw - 16px));}.jfrFacePanel{width:min(216px,calc(100vw - 16px));}.jfrFaceHeading{margin-bottom:4px;font-size:11px;}.jfrFaceCard{padding:7px 8px 8px;}.jfrFaceMain{grid-template-columns:30px minmax(0,1fr);gap:7px;}.jfrFaceCover{width:30px;height:30px;border-radius:4px;}.jfrFaceIcon{width:16px;height:16px;}.jfrFaceName{font-size:12px;line-height:1.1;}.jfrFaceRole{margin-top:3px;font-size:10px;}.jfrFacePanel.is-status .jfrFaceName{font-size:11px;}.jfrFacePanel.is-status .jfrFaceRole{font-size:9px;}.jfrFaceDebug{margin-top:4px;min-height:17px;padding:3px 5px;font-size:8px;}}'
        ].join('');
        document.head.appendChild(style);
    };

    FaceRecognitionOverlay.prototype.refreshSettings = function () {
        var self = this;
        if (!window.ApiClient || typeof window.ApiClient.getPluginConfiguration !== 'function') {
            return;
        }

        window.ApiClient.getPluginConfiguration(PLUGIN_ID).then(function (config) {
            self.settings.showDebugInfo = config.ShowOverlayDebugInfo === true || config.showOverlayDebugInfo === true;
            self.settings.pauseDebounceMs = Number(config.PauseDebounceMilliseconds || config.pauseDebounceMilliseconds || 2500);
            self.settings.cacheWindowSeconds = Number(config.CacheWindowSeconds || config.cacheWindowSeconds || 10);
            self.settings.requestTimeoutMs = Number(config.RequestTimeoutSeconds || config.requestTimeoutSeconds || 30) * 1000;
        }).catch(function () {
        });
    };

    FaceRecognitionOverlay.prototype.ensureOverlay = function () {
        var video = getActiveVideo();
        this.bindVideo(video);

        if (!video) {
            this.removeOverlay();
            return;
        }

        if (this.overlay && document.body.contains(this.overlay)) {
            return;
        }

        this.overlay = document.createElement('div');
        this.overlay.className = 'jfrFaceOverlay';

        this.panel = document.createElement('div');
        this.panel.className = 'jfrFacePanel is-hidden';
        this.panel.setAttribute('aria-live', 'polite');
        this.panel.addEventListener('pointerdown', this.stopOverlayEvent);
        this.panel.addEventListener('click', this.stopOverlayEvent);

        this.heading = document.createElement('div');
        this.heading.className = 'jfrFaceHeading';
        this.heading.textContent = 'Face recognition';

        this.card = document.createElement('div');
        this.card.className = 'jfrFaceCard';

        var main = document.createElement('div');
        main.className = 'jfrFaceMain';

        this.cover = document.createElement('div');
        this.cover.className = 'jfrFaceCover';
        this.cover.innerHTML = '<img alt=""><svg class="jfrFaceIcon" viewBox="0 0 24 24" aria-hidden="true"><path fill="currentColor" d="M12 12a4 4 0 1 0-4-4 4 4 0 0 0 4 4Zm0 2c-4.42 0-8 2.24-8 5v1h16v-1c0-2.76-3.58-5-8-5Z"/></svg>';
        this.coverImage = this.cover.querySelector('img');
        this.coverImage.addEventListener('error', function () {
            this.setCover('');
        }.bind(this));

        var text = document.createElement('div');
        this.title = document.createElement('div');
        this.title.className = 'jfrFaceName';
        this.role = document.createElement('div');
        this.role.className = 'jfrFaceRole';
        text.appendChild(this.title);
        text.appendChild(this.role);

        main.appendChild(this.cover);
        main.appendChild(text);
        this.card.appendChild(main);
        this.panel.appendChild(this.heading);
        this.panel.appendChild(this.card);

        this.debug = document.createElement('div');
        this.debug.className = 'jfrFaceDebug';
        this.debug.addEventListener('pointerdown', this.stopOverlayEvent);
        this.debug.addEventListener('click', this.stopOverlayEvent);

        this.overlay.appendChild(this.panel);
        this.overlay.appendChild(this.debug);
        document.body.appendChild(this.overlay);
    };

    FaceRecognitionOverlay.prototype.bindVideo = function (video) {
        if (this.currentVideo === video) {
            return;
        }

        if (this.currentVideo) {
            this.currentVideo.removeEventListener('pause', this.handlePause);
            this.currentVideo.removeEventListener('play', this.handlePlay);
            this.currentVideo.removeEventListener('playing', this.handlePlay);
            this.currentVideo.removeEventListener('ended', this.handlePlay);
            this.currentVideo.removeEventListener('emptied', this.handleVideoChange);
            this.currentVideo.removeEventListener('loadstart', this.handleVideoChange);
        }

        this.currentVideo = video || null;

        if (this.currentVideo) {
            this.currentVideo.addEventListener('pause', this.handlePause);
            this.currentVideo.addEventListener('play', this.handlePlay);
            this.currentVideo.addEventListener('playing', this.handlePlay);
            this.currentVideo.addEventListener('ended', this.handlePlay);
            this.currentVideo.addEventListener('emptied', this.handleVideoChange);
            this.currentVideo.addEventListener('loadstart', this.handleVideoChange);
        }
    };

    FaceRecognitionOverlay.prototype.handlePause = function (event) {
        var video = event && event.currentTarget ? event.currentTarget : this.currentVideo;
        var self = this;
        if (!video || video.ended) {
            return;
        }

        this.ensureOverlay();
        var now = Date.now();
        if (now - this.lastPauseAt < this.settings.pauseDebounceMs) {
            return;
        }

        this.lastPauseAt = now;
        var context = getPlaybackContext(video);
        if (!context.itemId || context.positionTicks === null) {
            this.setResponse({
                status: 'error',
                statusMessage: 'Could not read current Jellyfin playback context.'
            });
            return;
        }

        var key = this.cacheKey(context);
        if (this.cache[key]) {
            this.setResponse(this.cache[key]);
            return;
        }

        this.setBusy(true);
        this.setStatus('Recognizing actor', 'Extracting this paused frame');

        apiPostJson('Plugins/FaceRecognition/Recognize', context, this.settings.requestTimeoutMs).then(function (response) {
            response = response || { status: 'error', statusMessage: 'Empty response.' };
            self.cache[key] = response;
            self.setResponse(response);
        }).catch(function (error) {
            self.setResponse({
                status: 'error',
                statusMessage: error && error.message ? error.message : 'Recognition request failed.'
            });
        }).finally(function () {
            self.setBusy(false);
        });
    };

    FaceRecognitionOverlay.prototype.handlePlay = function () {
        if (this.isBusy) {
            return;
        }

        this.hide();
    };

    FaceRecognitionOverlay.prototype.handleVideoChange = function () {
        this.cache = {};
        this.hide();
    };

    FaceRecognitionOverlay.prototype.cacheKey = function (context) {
        var seconds = Math.round((Number(context.positionTicks) || 0) / TICKS_PER_SECOND);
        var windowSize = Math.max(1, this.settings.cacheWindowSeconds || 10);
        var rounded = Math.round(seconds / windowSize) * windowSize;
        return [context.itemId, context.mediaSourceId || '', rounded].join(':');
    };

    FaceRecognitionOverlay.prototype.setBusy = function (busy) {
        this.isBusy = busy;
        if (this.panel) {
            this.panel.classList.toggle('jfrFaceBusy', busy);
        }
    };

    FaceRecognitionOverlay.prototype.setStatus = function (title, subtitle) {
        if (!this.panel) {
            return;
        }

        this.panel.classList.remove('is-hidden');
        this.panel.classList.add('is-status');
        this.heading.textContent = 'Face recognition';
        this.title.textContent = title || '';
        this.role.textContent = subtitle || '';
        this.setCover('');
        this.setDebug('');
    };

    FaceRecognitionOverlay.prototype.setResponse = function (response) {
        if (!this.panel) {
            return;
        }

        var status = (response && (response.status || response.Status)) || 'error';
        var text = getStatusText(response || {});

        this.panel.classList.remove('is-hidden');
        this.panel.classList.toggle('is-status', status !== 'recognized');
        this.heading.textContent = status === 'recognized' ? 'Actor in frame' : 'Face recognition';
        this.title.textContent = text.title;
        this.role.textContent = text.subtitle;
        this.setCover(text.imageUrl);

        if (this.settings.showDebugInfo) {
            this.setDebug(stringifyDebug((response && (response.debug || response.Debug)) || ''));
        } else {
            this.setDebug('');
        }
    };

    FaceRecognitionOverlay.prototype.setCover = function (url) {
        if (!this.cover || !this.coverImage) {
            return;
        }

        if (url) {
            this.coverImage.src = getApiUrl(url);
            this.cover.classList.add('has-image');
        } else {
            this.coverImage.removeAttribute('src');
            this.cover.classList.remove('has-image');
        }
    };

    FaceRecognitionOverlay.prototype.setDebug = function (text) {
        if (this.debug) {
            this.debug.textContent = text || '';
        }
    };

    FaceRecognitionOverlay.prototype.hide = function () {
        if (this.panel) {
            this.panel.classList.add('is-hidden');
        }

        this.setDebug('');
    };

    FaceRecognitionOverlay.prototype.removeOverlay = function () {
        if (this.overlay) {
            this.overlay.remove();
            this.overlay = null;
            this.panel = null;
            this.debug = null;
        }
    };

    FaceRecognitionOverlay.prototype.stopOverlayEvent = function (event) {
        if (event) {
            event.stopPropagation();
        }
    };

    function start() {
        try {
            new FaceRecognitionOverlay();
        } catch (error) {
            console.warn('Face Recognition overlay failed to start.', error);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', start, { once: true });
    } else {
        start();
    }
}());
