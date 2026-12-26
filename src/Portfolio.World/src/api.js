// Loads the site owner's content from the ASP.NET Core API. When the API can't be reached the island still runs, with
// the owner's name and work left out: nothing about a real person is written into this code.

const NO_SITE = { profile: null, experience: [], projects: [], skills: [] };

const cache = {
    site: null,
    details: new Map(),
};

async function fetchJson(url, timeoutMs = 3500) {
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), timeoutMs);
    try {
        const res = await fetch(url, {
            headers: { Accept: 'application/json' },
            signal: controller.signal,
        });
        clearTimeout(timer);
        if (!res.ok) return null;
        return await res.json();
    } catch {
        clearTimeout(timer);
        return null;
    }
}

/**
 * Loads the profile, experience, skills and projects from /api/site, or piece by piece if that fails.
 * Whatever can't be loaded comes back empty.
 */
export async function loadSiteData() {
    if (cache.site) return cache.site;

    // 1. Primary: aggregated /api/site endpoint
    const site = await fetchJson('/api/site', 30000);     // a server that just woke up can take many seconds; no connection fails at once
    if (site) {
        cache.site = site;
        return site;
    }

    // 2. Secondary: parallel fetch of /api/projects, /api/experience, and /api/profile
    const [projects, experience, profile] = await Promise.all([
        fetchJson('/api/projects'),
        fetchJson('/api/experience'),
        fetchJson('/api/profile'),
    ]);

    cache.site = {
        ...NO_SITE,
        profile: profile ?? NO_SITE.profile,
        experience: experience ?? NO_SITE.experience,
        projects: projects ?? NO_SITE.projects,
    };
    return cache.site;
}

/**
 * Loads detailed case study for a project exhibit from /api/projects/{slug}.
 * Returns null when it can't be loaded: the panel then shows only the summary it already has.
 */
export async function fetchProjectDetail(slug) {
    if (!slug) return null;
    if (cache.details.has(slug)) return cache.details.get(slug);

    const detail = await fetchJson(`/api/projects/${encodeURIComponent(slug)}`);
    if (detail) cache.details.set(slug, detail);
    return detail;
}
