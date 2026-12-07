/**
 * SufiTheme - Viewport breakpoint (classic script for Blazor global invocation).
 * Loaded via script bundle; attaches SufiThemeViewportInit and SufiThemeViewportDispose to window.
 */
(function () {
    'use strict';
    var listeners = new Map();

    function getIsMobile(bp) {
        return typeof window !== 'undefined' && window.innerWidth <= (bp || 768);
    }

    window.SufiThemeViewportInit = function (dotNetRef, breakpointPx, id) {
        var bp = breakpointPx || 768;
        var current = getIsMobile(bp);
        function onResize() {
            var next = getIsMobile(bp);
            if (next !== current) {
                current = next;
                dotNetRef.invokeMethodAsync('OnViewportBreakpointChanged', next);
            }
        }
        // Rotation can report the previous width, then settle. Recheck after layout.
        function onOrientation() {
            onResize();
            if (typeof window !== 'undefined' && window.setTimeout) {
                window.setTimeout(onResize, 150);
            }
        }
        function detach() {
            window.removeEventListener('resize', onResize);
            window.removeEventListener('orientationchange', onOrientation);
        }
        if (id && listeners.has(id)) {
            listeners.get(id)();
            listeners.delete(id);
        }
        window.addEventListener('resize', onResize);
        window.addEventListener('orientationchange', onOrientation);
        listeners.set(id, detach);
        if (typeof window !== 'undefined' && window.setTimeout) {
            window.setTimeout(function () {
                var again = getIsMobile(bp);
                if (again !== current) {
                    current = again;
                    dotNetRef.invokeMethodAsync('OnViewportBreakpointChanged', again);
                }
            }, 150);
        }
        return current;
    };

    window.SufiThemeViewportDispose = function (id) {
        var detach = listeners.get(id);
        if (typeof detach === 'function') {
            detach();
            listeners.delete(id);
        }
    };

    var railListeners = new Map();

    function railPx(value) {
        var n = parseFloat(value);
        return isFinite(n) ? n : 0;
    }

    function measureIconRail(rail) {
        var header = rail.querySelector('.sufi-icon-rail__header');
        var footer = rail.querySelector('.sufi-icon-rail__footer');
        var nav = rail.querySelector('.sufi-icon-rail__nav');
        var avatar = rail.querySelector('.sufi-sidebar-user-avatar');
        var toolbar = footer ? footer.querySelector('.sufi-icon-rail__toolbar') : null;
        var navStyle = nav ? window.getComputedStyle(nav) : null;
        var footerStyle = footer ? window.getComputedStyle(footer) : null;
        var footerChrome = 0;
        if (footerStyle) {
            footerChrome = railPx(footerStyle.paddingTop) + railPx(footerStyle.paddingBottom)
                + railPx(footerStyle.borderTopWidth) + railPx(footerStyle.borderBottomWidth);
            if (toolbar && avatar) {
                footerChrome += railPx(footerStyle.rowGap || footerStyle.gap);
            }
        }
        var gap = navStyle ? railPx(navStyle.rowGap || navStyle.gap) : 0;
        var navChrome = navStyle ? railPx(navStyle.paddingTop) + railPx(navStyle.paddingBottom) : 0;
        return {
            railHeight: rail.clientHeight,
            headerHeight: header ? header.offsetHeight : 0,
            footerChrome: Math.round(footerChrome),
            avatarHeight: avatar ? avatar.offsetHeight : 0,
            navChrome: Math.round(navChrome),
            gap: Math.round(gap)
        };
    }

    window.SufiThemeIconRailFitInit = function (dotNetRef, id) {
        var key = id || 'rail';
        var previous = railListeners.get(key);
        if (typeof previous === 'function') {
            previous();
        }

        var observed = null;
        var observer = typeof ResizeObserver === 'function' ? new ResizeObserver(schedule) : null;
        var scheduled = false;
        var lastKey = '';
        var waiter = null;

        function findRail() {
            return document.querySelector('.sufi-dual-sidebar .sufi-icon-rail');
        }

        function watch(rail) {
            if (!observer || !rail || rail === observed) {
                return;
            }
            if (observed) {
                observer.unobserve(observed);
            }
            observed = rail;
            observer.observe(rail);
        }

        function schedule() {
            if (scheduled) {
                return;
            }
            scheduled = true;
            window.requestAnimationFrame(function () {
                scheduled = false;
                var rail = findRail();
                if (!rail) {
                    return;
                }
                watch(rail);
                var measured = measureIconRail(rail);
                var payloadKey = [
                    measured.railHeight,
                    measured.headerHeight,
                    measured.footerChrome,
                    measured.avatarHeight,
                    measured.navChrome,
                    measured.gap
                ].join(',');
                if (payloadKey === lastKey) {
                    return;
                }
                lastKey = payloadKey;
                dotNetRef.invokeMethodAsync(
                    'OnIconRailMeasured',
                    measured.railHeight,
                    measured.headerHeight,
                    measured.footerChrome,
                    measured.avatarHeight,
                    measured.navChrome,
                    measured.gap);
            });
        }

        function onDocumentClick(ev) {
            var panel = document.querySelector('.sufi-icon-rail__utilities-panel--open');
            if (!panel) {
                return;
            }
            var trigger = document.querySelector('.sufi-icon-rail__utilities-trigger');
            var target = ev.target;
            if (panel.contains(target) || (trigger && trigger.contains(target))) {
                return;
            }
            dotNetRef.invokeMethodAsync('OnIconRailUtilitiesDismiss');
        }

        function detach() {
            if (observer) {
                observer.disconnect();
            }
            if (waiter) {
                waiter.disconnect();
            }
            window.removeEventListener('resize', schedule);
            document.removeEventListener('click', onDocumentClick);
            railListeners.delete(key);
        }

        var rail = findRail();
        if (rail) {
            watch(rail);
        } else if (typeof MutationObserver === 'function' && document.body) {
            waiter = new MutationObserver(function () {
                if (!findRail()) {
                    return;
                }
                waiter.disconnect();
                waiter = null;
                schedule();
            });
            waiter.observe(document.body, { childList: true, subtree: true });
        }

        window.addEventListener('resize', schedule);
        document.addEventListener('click', onDocumentClick);
        railListeners.set(key, detach);
        schedule();
    };

    window.SufiThemeIconRailFitDispose = function (id) {
        var detach = railListeners.get(id || 'rail');
        if (typeof detach === 'function') {
            detach();
        }
    };
})();
