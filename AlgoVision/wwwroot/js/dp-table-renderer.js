(function (global) {
    'use strict';

    var CHECKPOINT_INTERVAL = 100;

    function createDpTableRenderer(elements) {
        var scrollContainer = elements.scrollContainer;
        var trackElement = elements.trackElement;
        var metaPillElement = elements.metaPillElement;
        var detailTextElement = elements.detailTextElement;
        var autoScrollCheckbox = elements.autoScrollCheckbox;

        var currentResult = null;
        var cellRefs = [];
        var checkpoints = [];
        var optimalPathSet = new Set();

        var liveDp = [];
        var liveCoinUsed = [];
        var renderedStepIndex = -1;
        var highlightedCurrentIdx = -1;
        var highlightedPredIdx = -1;
        var inspectedCellIdx = -1;
        var scrollRafId = null;
        var pendingScrollTarget = null;

        // Single delegated click listener instead of binding up to 501 individual closures
        if (trackElement) {
            trackElement.addEventListener('click', function (event) {
                var cell = event.target && event.target.closest ? event.target.closest('.dp-cell') : null;
                if (!cell) {
                    return;
                }
                var idx = Number(cell.getAttribute('data-dp-index'));
                if (Number.isInteger(idx) && idx >= 0 && idx < cellRefs.length) {
                    selectInspectedCell(idx);
                }
            });
        }

        function prefersReducedMotion() {
            return Boolean(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
        }

        function formatVal(value) {
            return value === null || value === undefined ? '∞' : String(value);
        }

        function buildCheckpoints(result) {
            var size = result.targetAmount + 1;
            var dp = new Array(size).fill(null);
            var coinUsed = new Array(size).fill(null);
            dp[0] = 0;

            var built = [{
                stepIndex: 0,
                dp: dp.slice(),
                coinUsed: coinUsed.slice()
            }];

            var steps = result.steps || [];
            for (var i = 0; i < steps.length; i++) {
                var step = steps[i];
                dp[step.amountBeingCalculated] = step.bestValueAfter;
                coinUsed[step.amountBeingCalculated] = step.coinUsedAfter;

                var stepNum = i + 1;
                if (stepNum % CHECKPOINT_INTERVAL === 0 || stepNum === steps.length) {
                    built.push({
                        stepIndex: stepNum,
                        dp: dp.slice(),
                        coinUsed: coinUsed.slice()
                    });
                }
            }

            return built;
        }

        function buildOptimalPathSet(result) {
            var set = new Set();
            if (!result || !result.isSolvable) {
                return set;
            }
            set.add(0);
            var hops = result.reconstructionPath || [];
            for (var i = 0; i < hops.length; i++) {
                set.add(hops[i].fromAmount);
                set.add(hops[i].toAmount);
            }
            return set;
        }

        function updateCellVisual(index) {
            var ref = cellRefs[index];
            if (!ref || !currentResult) {
                return;
            }

            var val = liveDp[index];
            var coin = liveCoinUsed[index];
            var isTarget = index === currentResult.targetAmount;
            var isBase = index === 0;
            var isComplete = renderedStepIndex === currentResult.totalSteps;
            var isReachable = val !== null && val !== undefined;

            ref.valueEl.textContent = formatVal(val);

            if (isBase) {
                ref.coinEl.textContent = 'base';
            } else if (coin !== null && coin !== undefined) {
                ref.coinEl.textContent = 'via ' + coin;
            } else {
                ref.coinEl.textContent = '—';
            }

            var el = ref.root;
            el.classList.remove(
                'is-base',
                'is-computed',
                'is-unreachable',
                'is-target',
                'is-target-solved',
                'is-target-unreachable',
                'is-optimal-path',
                'is-current',
                'is-predecessor',
                'is-updated'
            );

            var tagText = '';

            if (isBase) {
                el.classList.add('is-base');
            } else if (isReachable) {
                el.classList.add('is-computed');
            } else {
                el.classList.add('is-unreachable');
            }

            if (isComplete && currentResult.isSolvable && optimalPathSet.has(index)) {
                el.classList.add('is-optimal-path');
            }

            if (isTarget) {
                if (isComplete) {
                    if (currentResult.isSolvable) {
                        el.classList.add('is-target-solved');
                        tagText = 'Solved';
                    } else {
                        el.classList.add('is-target-unreachable');
                        tagText = 'No Sol.';
                    }
                } else {
                    el.classList.add('is-target');
                    tagText = 'Target';
                }
            }

            ref.tagEl.textContent = tagText;

            var statusDesc = isReachable
                ? ('minimum ' + val + (val === 1 ? ' coin' : ' coins'))
                : 'Unreachable';
            var coinDesc = isBase
                ? ', base case'
                : (coin !== null && coin !== undefined ? ', last coin ' + coin : '');
            var targetDesc = isTarget ? ', target amount' : '';
            el.setAttribute('aria-label', 'Amount ' + index + ': ' + statusDesc + coinDesc + targetDesc);
        }

        function applyStepHighlights(step, isFinalStaticView) {
            if (highlightedCurrentIdx >= 0 && highlightedCurrentIdx < cellRefs.length) {
                updateCellVisual(highlightedCurrentIdx);
            }
            if (highlightedPredIdx >= 0 && highlightedPredIdx < cellRefs.length && highlightedPredIdx !== highlightedCurrentIdx) {
                updateCellVisual(highlightedPredIdx);
            }

            highlightedCurrentIdx = -1;
            highlightedPredIdx = -1;

            if (!step || isFinalStaticView) {
                return;
            }

            var predIdx = step.predecessorAmount;
            var currIdx = step.amountBeingCalculated;

            if (predIdx >= 0 && predIdx < cellRefs.length && predIdx !== currIdx) {
                var predRef = cellRefs[predIdx];
                predRef.root.classList.add('is-predecessor');
                predRef.tagEl.textContent = 'dp[x−c]';
                highlightedPredIdx = predIdx;
            }

            if (currIdx >= 0 && currIdx < cellRefs.length) {
                var currRef = cellRefs[currIdx];
                if (step.wasUpdated) {
                    currRef.root.classList.add('is-updated');
                    currRef.tagEl.textContent = 'Updated';
                } else {
                    currRef.root.classList.add('is-current');
                    currRef.tagEl.textContent = 'Current';
                }
                highlightedCurrentIdx = currIdx;
            }
        }

        function performScroll(index, instant) {
            if (!scrollContainer || !autoScrollCheckbox || !autoScrollCheckbox.checked) {
                return;
            }
            var ref = cellRefs[index];
            if (!ref) {
                return;
            }

            var cellEl = ref.root;
            var containerWidth = scrollContainer.clientWidth;
            var maxScroll = scrollContainer.scrollWidth - containerWidth;
            if (maxScroll <= 0) {
                return;
            }

            var targetScrollLeft = cellEl.offsetLeft - (containerWidth / 2) + (cellEl.offsetWidth / 2);
            var clamped = Math.max(0, Math.min(targetScrollLeft, maxScroll));
            if (Math.abs(scrollContainer.scrollLeft - clamped) < 4) {
                return;
            }
            var useInstant = Boolean(instant || prefersReducedMotion());

            scrollContainer.scrollTo({
                left: clamped,
                behavior: useInstant ? 'auto' : 'smooth'
            });
        }

        function scrollToCell(index, instant) {
            if (!scrollContainer || !autoScrollCheckbox || !autoScrollCheckbox.checked) {
                return;
            }
            pendingScrollTarget = { index: index, instant: instant };
            if (scrollRafId !== null) {
                return;
            }
            scrollRafId = window.requestAnimationFrame(function () {
                scrollRafId = null;
                var target = pendingScrollTarget;
                pendingScrollTarget = null;
                if (target) {
                    performScroll(target.index, target.instant);
                }
            });
        }

        function updateCellDetailBar(index) {
            if (!detailTextElement || !currentResult) {
                return;
            }
            if (index < 0 || index >= liveDp.length) {
                detailTextElement.textContent = 'Click any cell in dp[0..' + currentResult.targetAmount + '] to inspect its value and last coin used.';
                return;
            }

            var val = liveDp[index];
            var coin = liveCoinUsed[index];
            if (index === 0) {
                detailTextElement.textContent = 'dp[0] = 0 · Base case (0 coins needed to make amount 0).';
                return;
            }

            if (val === null || val === undefined) {
                detailTextElement.textContent = 'dp[' + index + '] = ∞ · Currently unreachable at step ' + renderedStepIndex + '.';
                return;
            }

            var prevAmount = coin !== null && coin !== undefined ? (index - coin) : null;
            var suffix = prevAmount !== null
                ? (' · Last coin: ' + coin + ' (from dp[' + prevAmount + '] + 1)')
                : '';
            detailTextElement.textContent = 'dp[' + index + '] = ' + val + (val === 1 ? ' coin' : ' coins') + suffix;
        }

        function selectInspectedCell(index) {
            if (inspectedCellIdx >= 0 && inspectedCellIdx < cellRefs.length) {
                cellRefs[inspectedCellIdx].root.classList.remove('is-inspected');
            }
            inspectedCellIdx = index;
            if (inspectedCellIdx >= 0 && inspectedCellIdx < cellRefs.length) {
                cellRefs[inspectedCellIdx].root.classList.add('is-inspected');
            }
            updateCellDetailBar(inspectedCellIdx);
        }

        function updateMetaPill() {
            if (!metaPillElement || !currentResult) {
                return;
            }
            var cellCount = currentResult.targetAmount + 1;
            var cellLabel = cellCount === 1 ? '1 cell' : (cellCount + ' cells');
            var targetVal = liveDp[currentResult.targetAmount];
            var targetDisplay = targetVal === null || targetVal === undefined ? '∞' : String(targetVal);
            metaPillElement.textContent = cellLabel + ' · dp[' + currentResult.targetAmount + '] = ' + targetDisplay;
        }

        function restoreStateForStep(stepIndex) {
            var bestCp = checkpoints[0];
            for (var i = 1; i < checkpoints.length; i++) {
                if (checkpoints[i].stepIndex <= stepIndex) {
                    bestCp = checkpoints[i];
                } else {
                    break;
                }
            }

            liveDp = bestCp.dp.slice();
            liveCoinUsed = bestCp.coinUsed.slice();

            var steps = currentResult.steps || [];
            for (var s = bestCp.stepIndex; s < stepIndex; s++) {
                var step = steps[s];
                liveDp[step.amountBeingCalculated] = step.bestValueAfter;
                liveCoinUsed[step.amountBeingCalculated] = step.coinUsedAfter;
            }

            // At final step, enforce exact parity with authoritative backend dpTable/coinUsedTable
            if (stepIndex === currentResult.totalSteps && Array.isArray(currentResult.dpTable)) {
                for (var k = 0; k < currentResult.dpTable.length; k++) {
                    liveDp[k] = currentResult.dpTable[k];
                    liveCoinUsed[k] = currentResult.coinUsedTable ? currentResult.coinUsedTable[k] : null;
                }
            }
        }

        function init(result) {
            currentResult = result;
            cellRefs = [];
            highlightedCurrentIdx = -1;
            highlightedPredIdx = -1;
            inspectedCellIdx = -1;
            renderedStepIndex = -1;

            optimalPathSet = buildOptimalPathSet(result);
            checkpoints = buildCheckpoints(result);

            trackElement.textContent = '';
            var fragment = document.createDocumentFragment();
            var totalCells = result.targetAmount + 1;

            for (var i = 0; i < totalCells; i++) {
                var btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'dp-cell';
                btn.setAttribute('data-dp-index', String(i));

                var tag = document.createElement('span');
                tag.className = 'dp-cell-tag';
                tag.setAttribute('aria-hidden', 'true');

                var top = document.createElement('span');
                top.className = 'dp-cell-top';
                top.textContent = 'dp[' + i + ']';

                var val = document.createElement('span');
                val.className = 'dp-cell-value';
                val.textContent = i === 0 ? '0' : '∞';

                var coin = document.createElement('span');
                coin.className = 'dp-cell-coin';
                coin.textContent = i === 0 ? 'base' : '—';

                btn.appendChild(tag);
                btn.appendChild(top);
                btn.appendChild(val);
                btn.appendChild(coin);

                cellRefs.push({
                    root: btn,
                    tagEl: tag,
                    valueEl: val,
                    coinEl: coin
                });

                fragment.appendChild(btn);
            }

            trackElement.appendChild(fragment);
            liveDp = new Array(totalCells).fill(null);
            liveCoinUsed = new Array(totalCells).fill(null);
            liveDp[0] = 0;

            updateCellDetailBar(-1);
        }

        function renderAtStep(stepIndex, options) {
            if (!currentResult) {
                return;
            }

            var opts = options || {};
            var totalSteps = currentResult.totalSteps || 0;
            var clampedStep = Math.max(0, Math.min(stepIndex, totalSteps));
            var steps = currentResult.steps || [];
            var isFinalStaticView = Boolean(opts.isFinalStaticView);
            var wasComplete = renderedStepIndex === totalSteps;
            var isNowComplete = clampedStep === totalSteps;

            var canStepForward = renderedStepIndex >= 0 && clampedStep === renderedStepIndex + 1 && !wasComplete && !isNowComplete;
            var canStepBackward = renderedStepIndex > 0 && clampedStep === renderedStepIndex - 1 && !wasComplete;

            if (canStepForward) {
                var forwardStep = steps[clampedStep - 1];
                renderedStepIndex = clampedStep;
                liveDp[forwardStep.amountBeingCalculated] = forwardStep.bestValueAfter;
                liveCoinUsed[forwardStep.amountBeingCalculated] = forwardStep.coinUsedAfter;
                updateCellVisual(forwardStep.amountBeingCalculated);
            } else if (canStepBackward) {
                var revertedStep = steps[renderedStepIndex - 1];
                renderedStepIndex = clampedStep;
                liveDp[revertedStep.amountBeingCalculated] = revertedStep.bestValueBefore;
                liveCoinUsed[revertedStep.amountBeingCalculated] = revertedStep.coinUsedBefore;
                updateCellVisual(revertedStep.amountBeingCalculated);
            } else {
                renderedStepIndex = clampedStep;
                restoreStateForStep(clampedStep);
                for (var i = 0; i < cellRefs.length; i++) {
                    updateCellVisual(i);
                }
            }

            var activeStep = clampedStep > 0 ? steps[clampedStep - 1] : null;
            applyStepHighlights(activeStep, isFinalStaticView);
            updateMetaPill();

            if (inspectedCellIdx >= 0) {
                updateCellDetailBar(inspectedCellIdx);
            }

            if (opts.scroll !== false) {
                if (activeStep && !isFinalStaticView) {
                    scrollToCell(activeStep.amountBeingCalculated, Boolean(opts.instantScroll));
                } else if (isNowComplete) {
                    scrollToCell(currentResult.targetAmount, true);
                } else if (clampedStep === 0) {
                    scrollToCell(0, true);
                }
            }
        }

        function clear() {
            if (scrollRafId !== null) {
                window.cancelAnimationFrame(scrollRafId);
                scrollRafId = null;
            }
            pendingScrollTarget = null;
            currentResult = null;
            cellRefs = [];
            checkpoints = [];
            optimalPathSet = new Set();
            liveDp = [];
            liveCoinUsed = [];
            renderedStepIndex = -1;
            highlightedCurrentIdx = -1;
            highlightedPredIdx = -1;
            inspectedCellIdx = -1;
            if (trackElement) {
                trackElement.textContent = '';
            }
            if (metaPillElement) {
                metaPillElement.textContent = '';
            }
            if (detailTextElement) {
                detailTextElement.textContent = '';
            }
        }

        return {
            init: init,
            renderAtStep: renderAtStep,
            clear: clear
        };
    }

    global.AlgoVision = global.AlgoVision || {};
    global.AlgoVision.createDpTableRenderer = createDpTableRenderer;
})(window);
