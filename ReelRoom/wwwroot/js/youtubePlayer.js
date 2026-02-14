let youtubeApiTask = null;
const playerRegistry = {};
const playerReadyRegistry = {};

function ensureApiLoaded() {
  if (typeof window.YT !== 'undefined' && window.YT.Player) {
    return Promise.resolve();
  }

  if (youtubeApiTask) {
    return youtubeApiTask;
  }

  youtubeApiTask = new Promise((resolve) => {
    const script = document.createElement('script');
    script.src = 'https://www.youtube.com/iframe_api';
    window.onYouTubeIframeAPIReady = () => resolve();
    document.body.appendChild(script);
  });

  return youtubeApiTask;
}

async function initPlayer(elementId, dotNetRef, initialVideoId) {
  await ensureApiLoaded();

  if (playerRegistry[elementId]) {
    return;
  }

  const safeVideoId = sanitizeVideoId(initialVideoId);
  const playerOptions = {
    height: '100%',
    width: '100%',
    playerVars: {
      playsinline: 1,
      rel: 0,
      controls: 1,
    },
    events: {
      onReady: () => {
        playerReadyRegistry[elementId] = true;
      },
      onError: (event) => {
        if (!dotNetRef) {
          return;
        }

        const code = event?.data;
        const message = getPlayerErrorMessage(code);
        try {
          dotNetRef.invokeMethodAsync('OnPlayerError', message);
        }
        catch {
          // Ignore transient JS <-> .NET disposal races.
        }
      }
    },
  };

  if (safeVideoId) {
    playerOptions.videoId = safeVideoId;
  }

  playerRegistry[elementId] = new YT.Player(elementId, playerOptions);
  playerReadyRegistry[elementId] = false;
}

function getPlayerErrorMessage(code) {
  const mapped = {
    2: 'Invalid video configuration.',
    5: 'Video playback error.',
    100: 'Video not found.',
    101: 'Video is not embeddable.',
    150: 'Video is not embeddable.',
  };

  const detail = mapped[code];
  return detail ?? 'Video is not embeddable or blocked.';
}

function sanitizeVideoId(videoId) {
  if (typeof videoId !== 'string') {
    return null;
  }

  const trimmed = videoId.trim();
  if (!trimmed) {
    return null;
  }

  if (!/^[A-Za-z0-9_-]{11}$/.test(trimmed)) {
    return null;
  }

  return trimmed;
}

function getPlayer(elementId) {
  return playerRegistry[elementId];
}

function hasMethod(player, methodName) {
  return player && typeof player[methodName] === 'function';
}

function isPlayerReady(elementId, methodName) {
  const player = getPlayer(elementId);
  return hasMethod(player, methodName) && playerReadyRegistry[elementId];
}

async function waitForPlayer(elementId, methodName, maxAttempts = 80, intervalMs = 50) {
  for (let attempt = 0; attempt < maxAttempts; attempt++) {
    const player = getPlayer(elementId);
    if (isPlayerReady(elementId, methodName)) {
      return player;
    }

    await new Promise((resolve) => setTimeout(resolve, intervalMs));
  }

  return getPlayer(elementId);
}

export async function loadVideo(elementId, videoId) {
  const safeVideoId = sanitizeVideoId(videoId);
  if (!safeVideoId) {
    return;
  }

  try {
    const player = await waitForPlayer(elementId, 'loadVideoById');
    if (!player || !hasMethod(player, 'loadVideoById')) {
      return;
    }

    player.loadVideoById(safeVideoId);
  }
  catch {
    return;
  }
}

export async function play(elementId) {
  try {
    const player = await waitForPlayer(elementId, 'playVideo');
    if (!player || !hasMethod(player, 'playVideo')) {
      return;
    }

    player.playVideo();
  }
  catch {
    return;
  }
}

export async function pause(elementId) {
  try {
    const player = await waitForPlayer(elementId, 'pauseVideo');
    if (!player || !hasMethod(player, 'pauseVideo')) {
      return;
    }

    player.pauseVideo();
  }
  catch {
    return;
  }
}

export async function seekTo(elementId, seconds) {
  try {
    const player = await waitForPlayer(elementId, 'seekTo');
    if (!player || !hasMethod(player, 'seekTo')) {
      return;
    }

    player.seekTo(seconds, true);
  }
  catch {
    return;
  }
}

export async function getCurrentTime(elementId) {
  try {
    const player = await waitForPlayer(elementId, 'getCurrentTime');
    if (!player || typeof player.getCurrentTime !== 'function') {
      return 0;
    }

    return player.getCurrentTime();
  }
  catch {
    return 0;
  }
}

export async function getPlayerState(elementId) {
  try {
    const player = await waitForPlayer(elementId, 'getPlayerState');
    if (!player || typeof player.getPlayerState !== 'function') {
      return -1;
    }

    return player.getPlayerState();
  }
  catch {
    return -1;
  }
}

export { initPlayer };

window.youtubePlayer = {
  initPlayer,
  loadVideo,
  play,
  pause,
  seekTo,
  getCurrentTime,
  getPlayerState,
};
