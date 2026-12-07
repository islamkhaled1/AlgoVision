(function (global) {
    'use strict';

    function formatValue(value) {
        return value === null || value === undefined ? '∞' : String(value);
    }

    function formatMeasuredMs(ms) {
        if (typeof ms !== 'number' || !Number.isFinite(ms)) {
            return '0.00 ms';
        }
        if (ms < 0.01) {
            return ms.toFixed(4) + ' ms';
        }
        if (ms < 1) {
            return ms.toFixed(3) + ' ms';
        }
        return ms.toFixed(2) + ' ms';
    }

    function createUiController(dom) {
        function setLoading(isLoading) {
            if (dom.runBtn) {
                dom.runBtn.disabled = isLoading;
                dom.runBtn.setAttribute('aria-busy', isLoading ? 'true' : 'false');
            }
            if (dom.runBtnSpinner) {
                dom.runBtnSpinner.hidden = !isLoading;
            }
            if (dom.runBtnIcon) {
                dom.runBtnIcon.hidden = isLoading;
            }
            if (dom.runBtnText) {
                dom.runBtnText.textContent = isLoading ? 'Running...' : 'Run Algorithm';
            }
            if (dom.presetButtons) {
                for (var i = 0; i < dom.presetButtons.length; i++) {
                    dom.presetButtons[i].disabled = isLoading;
                }
            }
        }

        function setActivePreset(presetId) {
            if (!dom.presetButtons) {
                return;
            }
            for (var i = 0; i < dom.presetButtons.length; i++) {
                var btn = dom.presetButtons[i];
                var matches = Boolean(presetId) && btn.getAttribute('data-preset-id') === presetId;
                btn.classList.toggle('is-active', matches);
                btn.setAttribute('aria-pressed', matches ? 'true' : 'false');
            }
        }

        function clearErrors() {
            if (dom.targetInput) {
                dom.targetInput.setAttribute('aria-invalid', 'false');
            }
            if (dom.denominationsInput) {
                dom.denominationsInput.setAttribute('aria-invalid', 'false');
            }
            if (dom.targetError) {
                dom.targetError.textContent = '';
            }
            if (dom.denominationsError) {
                dom.denominationsError.textContent = '';
            }
            if (dom.errorBanner) {
                dom.errorBanner.hidden = true;
            }
            if (dom.errorBannerTitle) {
                dom.errorBannerTitle.textContent = '';
            }
            if (dom.errorBannerList) {
                dom.errorBannerList.textContent = '';
                dom.errorBannerList.hidden = true;
            }
            if (dom.errorBannerMessage) {
                dom.errorBannerMessage.textContent = '';
                dom.errorBannerMessage.hidden = true;
            }
        }

        function hideDedupNotice() {
            if (dom.dedupNotice) {
                dom.dedupNotice.hidden = true;
            }
            if (dom.dedupNoticeText) {
                dom.dedupNoticeText.textContent = '';
            }
        }

        function showValidationErrors(validationErrors, summaryMessage) {
            clearErrors();
            hideDedupNotice();

            var targetMessages = [];
            var denomMessages = [];
            var allMessages = [];

            var errors = Array.isArray(validationErrors) ? validationErrors : [];
            for (var i = 0; i < errors.length; i++) {
                var issue = errors[i];
                if (!issue || !issue.message) {
                    continue;
                }
                allMessages.push(issue.message);
                var field = String(issue.field || '').toLowerCase();
                if (field === 'targetamount') {
                    targetMessages.push(issue.message);
                } else if (field === 'denominations') {
                    denomMessages.push(issue.message);
                }
            }

            if (targetMessages.length > 0 && dom.targetInput && dom.targetError) {
                dom.targetInput.setAttribute('aria-invalid', 'true');
                dom.targetError.textContent = targetMessages.join(' ');
            }

            if (denomMessages.length > 0 && dom.denominationsInput && dom.denominationsError) {
                dom.denominationsInput.setAttribute('aria-invalid', 'true');
                dom.denominationsError.textContent = denomMessages.join(' ');
            }

            if (dom.errorBanner) {
                dom.errorBanner.hidden = false;
                if (dom.errorBannerTitle) {
                    dom.errorBannerTitle.textContent = 'Input Validation Error';
                }

                if (allMessages.length > 1 && dom.errorBannerList) {
                    dom.errorBannerList.textContent = '';
                    for (var m = 0; m < allMessages.length; m++) {
                        var li = document.createElement('li');
                        li.textContent = allMessages[m];
                        dom.errorBannerList.appendChild(li);
                    }
                    dom.errorBannerList.hidden = false;
                    if (dom.errorBannerMessage) {
                        dom.errorBannerMessage.hidden = true;
                    }
                } else if (dom.errorBannerMessage) {
                    dom.errorBannerMessage.textContent = allMessages[0] || summaryMessage || 'Please check your input values and try again.';
                    dom.errorBannerMessage.hidden = false;
                    if (dom.errorBannerList) {
                        dom.errorBannerList.hidden = true;
                    }
                }
            }
        }

        function showGeneralError(message) {
            clearErrors();
            hideDedupNotice();

            if (dom.errorBanner) {
                dom.errorBanner.hidden = false;
                if (dom.errorBannerTitle) {
                    dom.errorBannerTitle.textContent = 'Execution Error';
                }
                if (dom.errorBannerMessage) {
                    dom.errorBannerMessage.textContent = message || 'An unexpected error occurred. Please try again.';
                    dom.errorBannerMessage.hidden = false;
                }
                if (dom.errorBannerList) {
                    dom.errorBannerList.hidden = true;
                }
            }
        }

        function renderDeduplicationNotice(result) {
            if (!result || !result.removedDuplicateCount || result.removedDuplicateCount <= 0) {
                hideDedupNotice();
                return;
            }
            if (dom.dedupNotice && dom.dedupNoticeText) {
                var count = result.removedDuplicateCount;
                var noun = count === 1 ? 'duplicate denomination was' : 'duplicate denominations were';
                var sortedList = Array.isArray(result.denominations) ? result.denominations.join(', ') : '';
                dom.dedupNoticeText.textContent = count + ' ' + noun + ' automatically removed. Normalized sorted coins: [' + sortedList + '].';
                dom.dedupNotice.hidden = false;
            }
        }

        function resetWorkspaceDisplay() {
            if (dom.stepCounterLabel) {
                dom.stepCounterLabel.textContent = 'Step 0 of 0';
            }
            if (dom.stepProgressPct) {
                dom.stepProgressPct.textContent = '0%';
            }
            if (dom.stepScrubber) {
                dom.stepScrubber.min = '0';
                dom.stepScrubber.max = '0';
                dom.stepScrubber.value = '0';
                dom.stepScrubber.disabled = true;
                dom.stepScrubber.style.setProperty('--progress-pct', '0%');
                dom.stepScrubber.setAttribute('aria-valuetext', 'Step 0 of 0');
            }
            if (dom.playbackModePill) {
                dom.playbackModePill.classList.remove('is-playing', 'is-paused', 'is-complete');
                dom.playbackModePill.textContent = 'Ready';
            }
            if (dom.playBtn) { dom.playBtn.disabled = true; }
            if (dom.pauseBtn) { dom.pauseBtn.disabled = true; }
            if (dom.prevStepBtn) { dom.prevStepBtn.disabled = true; }
            if (dom.nextStepBtn) { dom.nextStepBtn.disabled = true; }
            if (dom.restartBtn) { dom.restartBtn.disabled = true; }
            if (dom.skipEndBtn) { dom.skipEndBtn.disabled = true; }
            if (dom.reconstructionPanel) { dom.reconstructionPanel.hidden = true; }
            if (dom.reconstructionTrack) { dom.reconstructionTrack.textContent = ''; }
            if (dom.reconstructionMeta) { dom.reconstructionMeta.textContent = ''; }
            if (dom.inspectorTitle) { dom.inspectorTitle.textContent = 'Execution Step Inspector'; }
            if (dom.inspectorFormula) { dom.inspectorFormula.textContent = 'dp[0] = 0'; }
            if (dom.inspectorExplanation) { dom.inspectorExplanation.textContent = ''; }
            setDecisionBadge('is-initial', 'Initial State');
            if (dom.metricAmountCard) { dom.metricAmountCard.classList.remove('is-highlight-primary'); }
            if (dom.metricPredCard) { dom.metricPredCard.classList.remove('is-highlight-cyan'); }
            if (dom.metricBestAfterCard) { dom.metricBestAfterCard.classList.remove('is-highlight-success'); }
            if (dom.metricCurrentAmount) { dom.metricCurrentAmount.textContent = '—'; }
            if (dom.metricCurrentCoin) { dom.metricCurrentCoin.textContent = '—'; }
            if (dom.metricPredecessor) { dom.metricPredecessor.textContent = '—'; }
            if (dom.metricCandidate) { dom.metricCandidate.textContent = '—'; }
            if (dom.metricBestBefore) { dom.metricBestBefore.textContent = '—'; }
            if (dom.metricBestAfter) { dom.metricBestAfter.textContent = '—'; }
        }

        function showEmptyState() {
            resetWorkspaceDisplay();
            if (dom.emptyStatePanel) {
                dom.emptyStatePanel.hidden = false;
            }
            if (dom.visualizationWorkspace) {
                dom.visualizationWorkspace.hidden = true;
            }
        }

        function showWorkspace() {
            if (dom.emptyStatePanel) {
                dom.emptyStatePanel.hidden = true;
            }
            if (dom.visualizationWorkspace) {
                dom.visualizationWorkspace.hidden = false;
            }
        }

        function renderSummary(result) {
            if (!result) {
                return;
            }

            // 1. Minimum Coins KPI
            if (dom.kpiMinCoins && dom.kpiMinCoinsSub && dom.kpiMinCoinsCard) {
                dom.kpiMinCoins.textContent = '';
                dom.kpiMinCoinsCard.classList.remove('kpi-tone-success', 'kpi-tone-danger', 'kpi-tone-info', 'kpi-tone-primary');

                if (result.isSolvable && result.minimumCoins !== null && result.minimumCoins !== undefined) {
                    dom.kpiMinCoins.textContent = String(result.minimumCoins);
                    if (result.status === 'ZeroTarget') {
                        dom.kpiMinCoinsCard.classList.add('kpi-tone-info');
                        dom.kpiMinCoinsSub.textContent = 'Base case: target amount 0 requires 0 coins.';
                    } else {
                        dom.kpiMinCoinsCard.classList.add('kpi-tone-success');
                        var word = result.minimumCoins === 1 ? 'coin' : 'coins';
                        dom.kpiMinCoinsSub.textContent = 'Optimal minimum ' + word + ' to reach amount ' + result.targetAmount + '.';
                    }
                } else {
                    var badge = document.createElement('span');
                    badge.className = 'kpi-nosolution-pill';
                    badge.textContent = 'No Solution';
                    dom.kpiMinCoins.appendChild(badge);
                    dom.kpiMinCoinsCard.classList.add('kpi-tone-danger');
                    dom.kpiMinCoinsSub.textContent = 'Target ' + result.targetAmount + ' is unreachable with these denominations.';
                }
            }

            // 2. Selected Coins KPI
            if (dom.kpiSelectedCoins && dom.kpiSelectedCoinsSub) {
                dom.kpiSelectedCoins.textContent = '';

                if (result.status === 'ZeroTarget') {
                    var emptySpan = document.createElement('span');
                    emptySpan.className = 'coin-empty-label';
                    emptySpan.textContent = 'Empty (0 coins)';
                    dom.kpiSelectedCoins.appendChild(emptySpan);
                    dom.kpiSelectedCoinsSub.textContent = 'No coins are selected for target 0.';
                } else if (!result.isSolvable) {
                    var unreachSpan = document.createElement('span');
                    unreachSpan.className = 'coin-empty-label';
                    unreachSpan.textContent = 'None — Unreachable';
                    dom.kpiSelectedCoins.appendChild(unreachSpan);
                    dom.kpiSelectedCoinsSub.textContent = 'No combination of coins sums to ' + result.targetAmount + '.';
                } else {
                    var coins = Array.isArray(result.selectedCoins) ? result.selectedCoins : [];
                    var maxChips = 12;
                    var renderCount = Math.min(coins.length, maxChips);

                    for (var c = 0; c < renderCount; c++) {
                        var chip = document.createElement('span');
                        chip.className = 'coin-chip';
                        chip.textContent = String(coins[c]);
                        chip.setAttribute('aria-label', 'Coin ' + coins[c]);
                        dom.kpiSelectedCoins.appendChild(chip);
                    }

                    if (coins.length > maxChips) {
                        var moreChip = document.createElement('span');
                        moreChip.className = 'coin-chip is-overflow';
                        moreChip.textContent = '+' + (coins.length - maxChips) + ' more';
                        dom.kpiSelectedCoins.appendChild(moreChip);
                    }

                    var counts = Array.isArray(result.selectedCoinCounts) ? result.selectedCoinCounts : [];
                    var groupedText = counts.map(function (item) {
                        return item.count + '×' + item.coin;
                    }).join(', ');

                    if (coins.length <= 10) {
                        dom.kpiSelectedCoinsSub.textContent = coins.join(' + ') + ' = ' + result.targetAmount + (groupedText ? ' (' + groupedText + ')' : '');
                    } else {
                        dom.kpiSelectedCoinsSub.textContent = 'Grouped: ' + groupedText + ' = ' + result.targetAmount;
                    }
                }
            }

            // 3. Target Amount & Normalized Denominations KPI
            if (dom.kpiTargetAmount && dom.kpiDenominationsChips) {
                dom.kpiTargetAmount.textContent = String(result.targetAmount);
                dom.kpiDenominationsChips.textContent = '';

                var denoms = Array.isArray(result.denominations) ? result.denominations : [];
                if (denoms.length === 0) {
                    var noDenoms = document.createElement('span');
                    noDenoms.className = 'kpi-sub';
                    noDenoms.textContent = 'No denominations supplied (valid for target 0).';
                    dom.kpiDenominationsChips.appendChild(noDenoms);
                } else {
                    for (var d = 0; d < denoms.length; d++) {
                        var dChip = document.createElement('span');
                        dChip.className = 'coin-chip is-denom';
                        dChip.textContent = String(denoms[d]);
                        dom.kpiDenominationsChips.appendChild(dChip);
                    }
                }
            }

            // 4. Algorithm Status KPI
            if (dom.kpiStatusBadge && dom.kpiStatusText && dom.kpiStatusSummary && dom.kpiStatusCard) {
                dom.kpiStatusBadge.classList.remove('is-optimal', 'is-zero', 'is-nosolution');
                dom.kpiStatusCard.classList.remove('kpi-tone-success', 'kpi-tone-danger', 'kpi-tone-info');

                var isOpt = result.status === 'OptimalSolutionFound';
                var isZero = result.status === 'ZeroTarget';

                if (isOpt) {
                    dom.kpiStatusBadge.classList.add('is-optimal');
                    dom.kpiStatusCard.classList.add('kpi-tone-success');
                } else if (isZero) {
                    dom.kpiStatusBadge.classList.add('is-zero');
                    dom.kpiStatusCard.classList.add('kpi-tone-info');
                } else {
                    dom.kpiStatusBadge.classList.add('is-nosolution');
                    dom.kpiStatusCard.classList.add('kpi-tone-danger');
                }

                if (dom.kpiStatusIconOptimal) { dom.kpiStatusIconOptimal.hidden = !isOpt; }
                if (dom.kpiStatusIconZero) { dom.kpiStatusIconZero.hidden = !isZero; }
                if (dom.kpiStatusIconNoSol) { dom.kpiStatusIconNoSol.hidden = (isOpt || isZero); }

                dom.kpiStatusText.textContent = result.statusLabel || result.status || 'Completed';
                dom.kpiStatusSummary.textContent = result.summaryMessage || '';
            }

            // 5. Time Complexity KPI
            if (dom.kpiTimeComplexity && dom.kpiTimeComplexitySub) {
                dom.kpiTimeComplexity.textContent = result.timeComplexity || 'O(n × A)';
                var nCount = Array.isArray(result.denominations) ? result.denominations.length : 0;
                dom.kpiTimeComplexitySub.textContent =
                    nCount + (nCount === 1 ? ' coin' : ' coins') +
                    ' × ' + result.targetAmount + ' amount · ' +
                    result.totalSteps + ' steps · ' +
                    result.totalUpdates + ' updates';
            }

            // 6. Space Complexity & Measured Execution Time KPI
            if (dom.kpiSpaceComplexity && dom.kpiRuntimeSub) {
                dom.kpiSpaceComplexity.textContent = result.spaceComplexity || 'O(A)';
                dom.kpiRuntimeSub.textContent =
                    'Measured Server DP: ' + formatMeasuredMs(result.measuredExecutionMs) +
                    ' · Trace adds view memory';
            }

            renderReconstructionTrail(result);
        }

        function renderReconstructionTrail(result) {
            if (!dom.reconstructionPanel || !dom.reconstructionTrack) {
                return;
            }

            var hops = (result && result.isSolvable && Array.isArray(result.reconstructionPath))
                ? result.reconstructionPath
                : [];

            if (hops.length === 0) {
                dom.reconstructionPanel.hidden = true;
                dom.reconstructionTrack.textContent = '';
                return;
            }

            dom.reconstructionPanel.hidden = false;
            dom.reconstructionTrack.textContent = '';

            if (dom.reconstructionMeta) {
                dom.reconstructionMeta.textContent = hops.length + (hops.length === 1 ? ' backtracking hop' : ' backtracking hops') + ' via coinUsed[x]';
            }

            var fragment = document.createDocumentFragment();
            var startNode = document.createElement('span');
            startNode.className = 'recon-node is-start';
            startNode.textContent = 'Target ' + hops[0].fromAmount;
            fragment.appendChild(startNode);

            var maxVisibleHops = 24;
            var isTruncated = hops.length > maxVisibleHops;
            var headCount = isTruncated ? 12 : hops.length;
            var tailStart = isTruncated ? (hops.length - 4) : hops.length;

            function appendHop(hop) {
                var edge = document.createElement('span');
                edge.className = 'recon-edge';
                edge.textContent = '− coin ' + hop.coinUsed + ' →';
                fragment.appendChild(edge);

                var node = document.createElement('span');
                node.className = hop.toAmount === 0 ? 'recon-node is-base' : 'recon-node';
                node.textContent = hop.toAmount === 0 ? '0 (Base)' : String(hop.toAmount);
                fragment.appendChild(node);
            }

            for (var i = 0; i < headCount; i++) {
                appendHop(hops[i]);
            }

            if (isTruncated) {
                var ellipsis = document.createElement('span');
                ellipsis.className = 'recon-edge';
                ellipsis.textContent = '… ' + (tailStart - headCount) + ' intermediate hops …';
                fragment.appendChild(ellipsis);

                var resumeNode = document.createElement('span');
                resumeNode.className = 'recon-node';
                resumeNode.textContent = String(hops[tailStart].fromAmount);
                fragment.appendChild(resumeNode);

                for (var j = tailStart; j < hops.length; j++) {
                    appendHop(hops[j]);
                }
            }

            dom.reconstructionTrack.appendChild(fragment);
        }

        function renderPlaybackControls(snapshot) {
            var hasResult = snapshot.hasResult;
            var total = snapshot.totalSteps;
            var current = snapshot.currentStep;
            var isPlaying = snapshot.isPlaying;
            var hasSteps = hasResult && total > 0;

            if (dom.playBtn) {
                dom.playBtn.disabled = !hasSteps || isPlaying;
            }
            if (dom.pauseBtn) {
                dom.pauseBtn.disabled = !hasSteps || !isPlaying;
            }
            if (dom.prevStepBtn) {
                dom.prevStepBtn.disabled = !hasSteps || current <= 0;
            }
            if (dom.nextStepBtn) {
                dom.nextStepBtn.disabled = !hasSteps || current >= total;
            }
            if (dom.restartBtn) {
                dom.restartBtn.disabled = !hasSteps || (current === 0 && !isPlaying);
            }
            if (dom.skipEndBtn) {
                dom.skipEndBtn.disabled = !hasSteps || (current >= total && !isPlaying && snapshot.isFinalStaticView);
            }
            if (dom.speedSelect) {
                dom.speedSelect.disabled = !hasSteps;
                if (dom.speedSelect.value !== snapshot.speedKey) {
                    dom.speedSelect.value = snapshot.speedKey;
                }
            }

            var pct = total > 0 ? Math.round((current / total) * 100) : 100;
            if (dom.stepScrubber) {
                if (hasSteps) {
                    dom.stepScrubber.min = '0';
                    dom.stepScrubber.max = String(total);
                    dom.stepScrubber.value = String(current);
                    dom.stepScrubber.disabled = false;
                    dom.stepScrubber.style.setProperty('--progress-pct', ((current / total) * 100) + '%');
                } else {
                    dom.stepScrubber.min = '0';
                    dom.stepScrubber.max = '1';
                    dom.stepScrubber.value = '1';
                    dom.stepScrubber.disabled = true;
                    dom.stepScrubber.style.setProperty('--progress-pct', '100%');
                }
                dom.stepScrubber.setAttribute('aria-valuetext', 'Step ' + current + ' of ' + total);
            }

            if (dom.stepCounterLabel) {
                if (!hasSteps && hasResult) {
                    dom.stepCounterLabel.textContent = 'Step 0 of 0 · Base State (No Transitions)';
                } else {
                    dom.stepCounterLabel.textContent = 'Step ' + current + ' of ' + total;
                }
            }

            if (dom.stepProgressPct) {
                dom.stepProgressPct.textContent = hasSteps ? (pct + '%') : '100%';
            }

            if (dom.playbackModePill) {
                dom.playbackModePill.classList.remove('is-playing', 'is-paused', 'is-complete');
                if (!hasSteps) {
                    dom.playbackModePill.textContent = 'Base State';
                } else if (isPlaying) {
                    dom.playbackModePill.classList.add('is-playing');
                    dom.playbackModePill.textContent = 'Playing · ' + snapshot.speedKey + '×';
                } else if (current === 0) {
                    dom.playbackModePill.textContent = 'Initial State (Step 0)';
                } else if (current >= total) {
                    dom.playbackModePill.classList.add('is-complete');
                    dom.playbackModePill.textContent = snapshot.isFinalStaticView
                        ? 'Completed — Click Play or Restart to Animate'
                        : 'Animation Complete';
                } else {
                    dom.playbackModePill.classList.add('is-paused');
                    dom.playbackModePill.textContent = 'Paused at Step ' + current;
                }
            }
        }

        function setDecisionBadge(reasonKey, labelText) {
            if (!dom.inspectorDecisionBadge || !dom.inspectorDecisionText) {
                return;
            }
            dom.inspectorDecisionBadge.classList.remove('is-improved', 'is-notbetter', 'is-tie', 'is-unreachable', 'is-initial');
            dom.inspectorDecisionBadge.classList.add(reasonKey);
            dom.inspectorDecisionText.textContent = labelText;

            if (dom.decisionIconImproved) { dom.decisionIconImproved.hidden = reasonKey !== 'is-improved'; }
            if (dom.decisionIconTie) { dom.decisionIconTie.hidden = reasonKey !== 'is-tie'; }
            if (dom.decisionIconNotBetter) { dom.decisionIconNotBetter.hidden = reasonKey !== 'is-notbetter'; }
            if (dom.decisionIconUnreachable) { dom.decisionIconUnreachable.hidden = reasonKey !== 'is-unreachable'; }
            if (dom.decisionIconInitial) { dom.decisionIconInitial.hidden = reasonKey !== 'is-initial'; }
        }

        function renderStepInspector(snapshot) {
            if (!snapshot.hasResult || !snapshot.result) {
                return;
            }

            var result = snapshot.result;
            var step = snapshot.step;
            var total = snapshot.totalSteps;

            // Avoid flooding screen readers during high-speed auto playback
            if (dom.inspectorExplanationWrap) {
                dom.inspectorExplanationWrap.setAttribute('aria-live', snapshot.isPlaying ? 'off' : 'polite');
            }

            if (dom.metricAmountCard) { dom.metricAmountCard.classList.remove('is-highlight-primary'); }
            if (dom.metricPredCard) { dom.metricPredCard.classList.remove('is-highlight-cyan'); }
            if (dom.metricBestAfterCard) { dom.metricBestAfterCard.classList.remove('is-highlight-success'); }

            if (!step) {
                if (total === 0) {
                    dom.inspectorTitle.textContent = 'Base State (0 Transitions)';
                    dom.inspectorFormula.textContent = result.targetAmount === 0
                        ? 'dp[0] = 0'
                        : 'dp[0] = 0; no coin ≤ ' + result.targetAmount;
                    setDecisionBadge(result.isSolvable ? 'is-improved' : 'is-unreachable', result.isSolvable ? 'Base Case Solved' : 'No Valid Coins');
                    dom.metricCurrentAmount.textContent = String(result.targetAmount);
                    dom.metricCurrentCoin.textContent = '—';
                    dom.metricPredecessor.textContent = '—';
                    dom.metricCandidate.textContent = '—';
                    dom.metricBestBefore.textContent = formatValue(result.dpTable ? result.dpTable[result.targetAmount] : null);
                    dom.metricBestAfter.textContent = formatValue(result.dpTable ? result.dpTable[result.targetAmount] : null);
                    dom.inspectorExplanation.textContent = result.summaryMessage || 'Base case initialized.';
                } else {
                    dom.inspectorTitle.textContent = 'Initial State · Step 0 of ' + total;
                    dom.inspectorFormula.textContent = 'dp[0] = 0;  dp[1..' + result.targetAmount + '] = ∞';
                    setDecisionBadge('is-initial', 'Initial State');
                    dom.metricCurrentAmount.textContent = '0 (Base)';
                    dom.metricCurrentCoin.textContent = '—';
                    dom.metricPredecessor.textContent = '—';
                    dom.metricCandidate.textContent = '—';
                    dom.metricBestBefore.textContent = '0';
                    dom.metricBestAfter.textContent = '0';
                    dom.inspectorExplanation.textContent = 'Base case initialized: dp[0] = 0 and all amounts 1..' + result.targetAmount + ' start as unreachable (∞). Press Play or Next Step to animate every DP transition.';
                }
                return;
            }

            var x = step.amountBeingCalculated;
            var coin = step.coinBeingTried;
            var pred = step.predecessorAmount;
            var predVal = formatValue(step.predecessorValue);
            var candVal = formatValue(step.candidateValue);
            var beforeVal = formatValue(step.bestValueBefore);
            var afterVal = formatValue(step.bestValueAfter);

            dom.inspectorTitle.textContent = 'Step ' + step.stepIndex + ' of ' + total;

            if (step.predecessorValue === null || step.predecessorValue === undefined) {
                dom.inspectorFormula.textContent = 'dp[' + x + ']: dp[' + pred + '] = ∞ → skip coin ' + coin;
            } else {
                dom.inspectorFormula.textContent =
                    'dp[' + x + '] = min(' + beforeVal + ', dp[' + pred + '] + 1) = min(' + beforeVal + ', ' + predVal + ' + 1) = ' + afterVal;
            }

            if (step.decisionReason === 'Improved') {
                setDecisionBadge('is-improved', 'Updated');
                if (dom.metricBestAfterCard) { dom.metricBestAfterCard.classList.add('is-highlight-success'); }
            } else if (step.decisionReason === 'TieKeptExisting') {
                setDecisionBadge('is-tie', 'Tie — Kept Best');
            } else if (step.decisionReason === 'PredecessorUnreachable') {
                setDecisionBadge('is-unreachable', 'Unreachable');
            } else {
                setDecisionBadge('is-notbetter', 'Not Better');
            }

            if (dom.metricAmountCard) { dom.metricAmountCard.classList.add('is-highlight-primary'); }
            if (dom.metricPredCard) { dom.metricPredCard.classList.add('is-highlight-cyan'); }

            dom.metricCurrentAmount.textContent = 'x = ' + x;
            dom.metricCurrentCoin.textContent = 'c = ' + coin;
            dom.metricPredecessor.textContent = 'dp[' + pred + '] = ' + predVal;
            dom.metricCandidate.textContent = step.candidateValue === null || step.candidateValue === undefined
                ? '∞ (skip)'
                : (predVal + ' + 1 = ' + candVal);
            dom.metricBestBefore.textContent = beforeVal;
            dom.metricBestAfter.textContent = afterVal;
            dom.inspectorExplanation.textContent = step.explanation || '';
        }

        function initMobileDrawer() {
            if (!dom.mobileMenuBtn || !dom.mobileDrawer) {
                return;
            }

            function closeDrawer() {
                dom.mobileDrawer.classList.remove('is-open');
                dom.mobileMenuBtn.setAttribute('aria-expanded', 'false');
            }

            dom.mobileMenuBtn.addEventListener('click', function () {
                var willOpen = !dom.mobileDrawer.classList.contains('is-open');
                dom.mobileDrawer.classList.toggle('is-open', willOpen);
                dom.mobileMenuBtn.setAttribute('aria-expanded', willOpen ? 'true' : 'false');
            });

            var drawerLinks = dom.mobileDrawer.querySelectorAll('a');
            for (var i = 0; i < drawerLinks.length; i++) {
                drawerLinks[i].addEventListener('click', closeDrawer);
            }

            document.addEventListener('keydown', function (event) {
                if (event.key === 'Escape' && dom.mobileDrawer.classList.contains('is-open')) {
                    closeDrawer();
                    dom.mobileMenuBtn.focus();
                }
            });
        }

        return {
            setLoading: setLoading,
            setActivePreset: setActivePreset,
            clearErrors: clearErrors,
            hideDedupNotice: hideDedupNotice,
            showValidationErrors: showValidationErrors,
            showGeneralError: showGeneralError,
            renderDeduplicationNotice: renderDeduplicationNotice,
            showEmptyState: showEmptyState,
            showWorkspace: showWorkspace,
            renderSummary: renderSummary,
            renderPlaybackControls: renderPlaybackControls,
            renderStepInspector: renderStepInspector,
            initMobileDrawer: initMobileDrawer
        };
    }

    global.AlgoVision = global.AlgoVision || {};
    global.AlgoVision.createUiController = createUiController;
})(window);
