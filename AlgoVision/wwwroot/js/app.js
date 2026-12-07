(function (global) {
    'use strict';

    function initIcons() {
        if (global.lucide && typeof global.lucide.createIcons === 'function') {
            global.lucide.createIcons();
        }
    }

    function queryDom() {
        return {
            // Navigation
            mobileMenuBtn: document.getElementById('mobileMenuBtn'),
            mobileDrawer: document.getElementById('mobileDrawer'),

            // Hero CTA
            launchVisualizerBtn: document.getElementById('launchVisualizerBtn'),

            // Workspace Root & Form
            workspaceRoot: document.getElementById('visualizerWorkspace'),
            form: document.getElementById('coinChangeForm'),
            targetInput: document.getElementById('targetAmountInput'),
            denominationsInput: document.getElementById('denominationsInput'),
            targetError: document.getElementById('targetAmountError'),
            denominationsError: document.getElementById('denominationsError'),
            runBtn: document.getElementById('runAlgorithmBtn'),
            runBtnSpinner: document.getElementById('runBtnSpinner'),
            runBtnIcon: document.getElementById('runBtnIcon'),
            runBtnText: document.getElementById('runBtnText'),
            resetBtn: document.getElementById('resetBtn'),
            presetButtons: document.querySelectorAll('.preset-chip'),
            presetLoadTriggers: document.querySelectorAll('[data-preset-load]'),
            emptyQuickRunBtn: document.getElementById('emptyQuickRunBtn'),

            // Alerts
            errorBanner: document.getElementById('errorBanner'),
            errorBannerTitle: document.getElementById('errorBannerTitle'),
            errorBannerMessage: document.getElementById('errorBannerMessage'),
            errorBannerList: document.getElementById('errorBannerList'),
            dedupNotice: document.getElementById('dedupNotice'),
            dedupNoticeText: document.getElementById('dedupNoticeText'),

            // State Regions
            emptyStatePanel: document.getElementById('emptyStatePanel'),
            visualizationWorkspace: document.getElementById('visualizationWorkspace'),

            // KPI Cards
            kpiMinCoinsCard: document.getElementById('kpiMinCoinsCard'),
            kpiMinCoins: document.getElementById('kpiMinCoins'),
            kpiMinCoinsSub: document.getElementById('kpiMinCoinsSub'),
            kpiSelectedCoins: document.getElementById('kpiSelectedCoins'),
            kpiSelectedCoinsSub: document.getElementById('kpiSelectedCoinsSub'),
            kpiTargetAmount: document.getElementById('kpiTargetAmount'),
            kpiDenominationsChips: document.getElementById('kpiDenominationsChips'),
            kpiStatusCard: document.getElementById('kpiStatusCard'),
            kpiStatusBadge: document.getElementById('kpiStatusBadge'),
            kpiStatusIconOptimal: document.getElementById('kpiStatusIconOptimal'),
            kpiStatusIconZero: document.getElementById('kpiStatusIconZero'),
            kpiStatusIconNoSol: document.getElementById('kpiStatusIconNoSol'),
            kpiStatusText: document.getElementById('kpiStatusText'),
            kpiStatusSummary: document.getElementById('kpiStatusSummary'),
            kpiTimeComplexity: document.getElementById('kpiTimeComplexity'),
            kpiTimeComplexitySub: document.getElementById('kpiTimeComplexitySub'),
            kpiSpaceComplexity: document.getElementById('kpiSpaceComplexity'),
            kpiRuntimeSub: document.getElementById('kpiRuntimeSub'),

            // Reconstruction Trail
            reconstructionPanel: document.getElementById('reconstructionPanel'),
            reconstructionMeta: document.getElementById('reconstructionMeta'),
            reconstructionTrack: document.getElementById('reconstructionTrack'),

            // Playback Controls
            playbackModePill: document.getElementById('playbackModePill'),
            playBtn: document.getElementById('playBtn'),
            pauseBtn: document.getElementById('pauseBtn'),
            prevStepBtn: document.getElementById('prevStepBtn'),
            nextStepBtn: document.getElementById('nextStepBtn'),
            restartBtn: document.getElementById('restartBtn'),
            skipEndBtn: document.getElementById('skipEndBtn'),
            speedSelect: document.getElementById('speedSelect'),
            stepCounterLabel: document.getElementById('stepCounterLabel'),
            stepProgressPct: document.getElementById('stepProgressPct'),
            stepScrubber: document.getElementById('stepScrubber'),

            // Live Step Inspector
            inspectorTitle: document.getElementById('inspectorTitle'),
            inspectorFormula: document.getElementById('inspectorFormula'),
            inspectorDecisionBadge: document.getElementById('inspectorDecisionBadge'),
            decisionIconImproved: document.getElementById('decisionIconImproved'),
            decisionIconTie: document.getElementById('decisionIconTie'),
            decisionIconNotBetter: document.getElementById('decisionIconNotBetter'),
            decisionIconUnreachable: document.getElementById('decisionIconUnreachable'),
            decisionIconInitial: document.getElementById('decisionIconInitial'),
            inspectorDecisionText: document.getElementById('inspectorDecisionText'),
            metricAmountCard: document.getElementById('metricAmountCard'),
            metricPredCard: document.getElementById('metricPredCard'),
            metricBestAfterCard: document.getElementById('metricBestAfterCard'),
            metricCurrentAmount: document.getElementById('metricCurrentAmount'),
            metricCurrentCoin: document.getElementById('metricCurrentCoin'),
            metricPredecessor: document.getElementById('metricPredecessor'),
            metricCandidate: document.getElementById('metricCandidate'),
            metricBestBefore: document.getElementById('metricBestBefore'),
            metricBestAfter: document.getElementById('metricBestAfter'),
            inspectorExplanationWrap: document.getElementById('inspectorExplanationWrap'),
            inspectorExplanation: document.getElementById('inspectorExplanation'),

            // DP Table
            dpTableScroll: document.getElementById('dpTableScroll'),
            dpCellsTrack: document.getElementById('dpCellsTrack'),
            dpTableMetaPill: document.getElementById('dpTableMetaPill'),
            dpCellDetailText: document.getElementById('dpCellDetailText'),
            autoScrollToggle: document.getElementById('autoScrollToggle')
        };
    }

    function bootstrap() {
        var AV = global.AlgoVision;
        if (!AV) {
            return;
        }

        initIcons();
        var dom = queryDom();
        var ui = AV.createUiController(dom);
        ui.initMobileDrawer();

        // Only wire visualizer controllers on pages that contain the visualizer workspace
        if (!dom.workspaceRoot || !dom.form) {
            return;
        }

        var executeUrl = dom.workspaceRoot.getAttribute('data-execute-url') || '/CoinChange/Execute';
        var defaultTarget = dom.workspaceRoot.getAttribute('data-default-amount') || '11';
        var defaultDenominations = dom.workspaceRoot.getAttribute('data-default-denominations') || '1, 2, 5';

        var dpRenderer = AV.createDpTableRenderer({
            scrollContainer: dom.dpTableScroll,
            trackElement: dom.dpCellsTrack,
            metaPillElement: dom.dpTableMetaPill,
            detailTextElement: dom.dpCellDetailText,
            autoScrollCheckbox: dom.autoScrollToggle
        });

        var playback = AV.createPlaybackEngine(function (snapshot) {
            if (!snapshot.hasResult) {
                ui.showEmptyState();
                return;
            }

            ui.renderPlaybackControls(snapshot);
            ui.renderStepInspector(snapshot);

            if (snapshot.reason !== 'speed') {
                dpRenderer.renderAtStep(snapshot.currentStep, {
                    isFinalStaticView: snapshot.isFinalStaticView,
                    instantScroll: snapshot.isFastPlayback || snapshot.reason === 'seek' || snapshot.reason === 'load',
                    scroll: snapshot.reason !== 'pause'
                });
            }
        });

        async function runAlgorithm(presetId) {
            ui.clearErrors();
            ui.setLoading(true);
            playback.pause();

            var response = await AV.ApiClient.executeCoinChange({
                executeUrl: executeUrl,
                targetAmountInput: dom.targetInput ? dom.targetInput.value : '',
                denominationsInput: dom.denominationsInput ? dom.denominationsInput.value : '',
                formElement: dom.form
            });

            if (response.aborted) {
                return;
            }

            ui.setLoading(false);

            if (!response.ok) {
                // Stop timers and clear stale visualization so invalid input never shows misleading results
                playback.reset();
                dpRenderer.clear();
                ui.setActivePreset(null);

                if (response.isValidationError && response.data) {
                    ui.showValidationErrors(response.data.validationErrors, response.data.summaryMessage);
                } else {
                    ui.showGeneralError(response.errorMessage);
                }
                return;
            }

            var result = response.data;
            ui.setActivePreset(presetId || null);
            ui.renderDeduplicationNotice(result);
            ui.renderSummary(result);
            dpRenderer.init(result);
            ui.showWorkspace();
            playback.load(result);
        }

        function handleReset() {
            AV.ApiClient.cancelPending();
            playback.reset();
            dpRenderer.clear();
            ui.setLoading(false);
            ui.clearErrors();
            ui.hideDedupNotice();
            ui.setActivePreset(null);

            if (dom.targetInput) {
                dom.targetInput.value = defaultTarget;
            }
            if (dom.denominationsInput) {
                dom.denominationsInput.value = defaultDenominations;
            }
            if (dom.speedSelect) {
                dom.speedSelect.value = '1';
            }
            playback.setSpeed('1');
            ui.showEmptyState();
        }

        // Form submission
        dom.form.addEventListener('submit', function (event) {
            event.preventDefault();
            runAlgorithm(null);
        });

        // Reset button
        if (dom.resetBtn) {
            dom.resetBtn.addEventListener('click', handleReset);
        }

        // Empty-state quick run shortcut
        if (dom.emptyQuickRunBtn) {
            dom.emptyQuickRunBtn.addEventListener('click', function () {
                runAlgorithm('standard-change');
            });
        }

        // Hero Launch Visualizer CTA
        if (dom.launchVisualizerBtn) {
            dom.launchVisualizerBtn.addEventListener('click', function () {
                var section = document.getElementById('visualizer');
                if (section) {
                    section.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }
                if (dom.targetInput) {
                    window.setTimeout(function () {
                        dom.targetInput.focus({ preventScroll: true });
                    }, 350);
                }
            });
        }

        // Input editing clears active preset highlight & field invalid state
        if (dom.targetInput) {
            dom.targetInput.addEventListener('input', function () {
                ui.setActivePreset(null);
                dom.targetInput.setAttribute('aria-invalid', 'false');
                if (dom.targetError) {
                    dom.targetError.textContent = '';
                }
            });
        }

        if (dom.denominationsInput) {
            dom.denominationsInput.addEventListener('input', function () {
                ui.setActivePreset(null);
                dom.denominationsInput.setAttribute('aria-invalid', 'false');
                if (dom.denominationsError) {
                    dom.denominationsError.textContent = '';
                }
            });
        }

        // Example Preset Chips
        for (var i = 0; i < dom.presetButtons.length; i++) {
            dom.presetButtons[i].addEventListener('click', function (event) {
                var btn = event.currentTarget;
                var presetId = btn.getAttribute('data-preset-id');
                var presetTarget = btn.getAttribute('data-target');
                var presetDenoms = btn.getAttribute('data-denominations');

                if (dom.targetInput && presetTarget !== null) {
                    dom.targetInput.value = presetTarget;
                }
                if (dom.denominationsInput && presetDenoms !== null) {
                    dom.denominationsInput.value = presetDenoms;
                }

                runAlgorithm(presetId);
            });
        }

        // Guide "Load Greedy Trap into Visualizer" triggers
        for (var t = 0; t < dom.presetLoadTriggers.length; t++) {
            dom.presetLoadTriggers[t].addEventListener('click', function (event) {
                var targetPresetId = event.currentTarget.getAttribute('data-preset-load');
                var matchingChip = document.querySelector('.preset-chip[data-preset-id="' + targetPresetId + '"]');
                var section = document.getElementById('visualizer');
                if (section) {
                    section.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }
                if (matchingChip) {
                    matchingChip.click();
                }
            });
        }

        // Playback Controls
        if (dom.playBtn) {
            dom.playBtn.addEventListener('click', function () { playback.play(); });
        }
        if (dom.pauseBtn) {
            dom.pauseBtn.addEventListener('click', function () { playback.pause(); });
        }
        if (dom.prevStepBtn) {
            dom.prevStepBtn.addEventListener('click', function () { playback.prevStep(); });
        }
        if (dom.nextStepBtn) {
            dom.nextStepBtn.addEventListener('click', function () { playback.nextStep(); });
        }
        if (dom.restartBtn) {
            dom.restartBtn.addEventListener('click', function () { playback.restart(); });
        }
        if (dom.skipEndBtn) {
            dom.skipEndBtn.addEventListener('click', function () { playback.jumpToEnd(); });
        }
        if (dom.speedSelect) {
            dom.speedSelect.addEventListener('change', function (event) {
                playback.setSpeed(event.target.value);
            });
        }
        if (dom.stepScrubber) {
            dom.stepScrubber.addEventListener('input', function (event) {
                playback.seekTo(event.target.value);
            });
        }

        // Ensure DP Table nav links scroll smoothly to #visualizer even before first run
        var dpAnchorLinks = document.querySelectorAll('a[href$="#dpTableSection"]');
        for (var a = 0; a < dpAnchorLinks.length; a++) {
            dpAnchorLinks[a].addEventListener('click', function (event) {
                if (dom.visualizationWorkspace && dom.visualizationWorkspace.hidden) {
                    var vizSection = document.getElementById('visualizer');
                    if (vizSection) {
                        event.preventDefault();
                        vizSection.scrollIntoView({ behavior: 'smooth', block: 'start' });
                    }
                }
            });
        }

        // Keyboard shortcuts for fast step inspection (only when not focused in form inputs)
        document.addEventListener('keydown', function (event) {
            var snap = playback.getSnapshot();
            if (!snap.hasResult || snap.totalSteps === 0) {
                return;
            }

            var active = document.activeElement;
            var tag = active ? active.tagName.toLowerCase() : '';
            if (tag === 'input' || tag === 'textarea' || tag === 'select' || (active && active.isContentEditable)) {
                return;
            }

            if (event.key === 'ArrowRight') {
                event.preventDefault();
                playback.nextStep();
            } else if (event.key === 'ArrowLeft') {
                event.preventDefault();
                playback.prevStep();
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', bootstrap);
    } else {
        bootstrap();
    }
})(window);
