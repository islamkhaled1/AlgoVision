(function (global) {
    'use strict';

    var SPEED_DELAYS_MS = {
        '0.25': 1800,
        '0.5': 1000,
        '1': 550,
        '2': 260,
        '4': 115,
        '8': 45
    };

    function createPlaybackEngine(onStateChange) {
        var result = null;
        var currentStep = 0;
        var totalSteps = 0;
        var isPlaying = false;
        var isFinalStaticView = true;
        var speedKey = '1';
        var timerId = null;

        function clearTimer() {
            if (timerId !== null) {
                window.clearTimeout(timerId);
                timerId = null;
            }
        }

        function getDelayMs() {
            return SPEED_DELAYS_MS[speedKey] || 550;
        }

        function getSnapshot(extra) {
            var step = (result && currentStep > 0 && result.steps && currentStep <= result.steps.length)
                ? result.steps[currentStep - 1]
                : null;

            return {
                hasResult: Boolean(result),
                result: result,
                currentStep: currentStep,
                totalSteps: totalSteps,
                step: step,
                isPlaying: isPlaying,
                isFinalStaticView: isFinalStaticView,
                speedKey: speedKey,
                isFastPlayback: isPlaying && Number(speedKey) >= 4,
                reason: (extra && extra.reason) || 'update'
            };
        }

        function emit(reason) {
            if (typeof onStateChange === 'function') {
                onStateChange(getSnapshot({ reason: reason }));
            }
        }

        function scheduleNextTick() {
            clearTimer();
            if (!isPlaying || !result) {
                return;
            }

            timerId = window.setTimeout(function () {
                timerId = null;
                if (!isPlaying || !result) {
                    return;
                }

                if (currentStep < totalSteps) {
                    currentStep += 1;
                    var reachedEnd = currentStep >= totalSteps;
                    if (reachedEnd) {
                        isPlaying = false;
                        isFinalStaticView = false;
                        emit('complete');
                    } else {
                        isFinalStaticView = false;
                        emit('tick');
                        scheduleNextTick();
                    }
                } else {
                    isPlaying = false;
                    emit('complete');
                }
            }, getDelayMs());
        }

        function load(newResult) {
            clearTimer();
            result = newResult;
            totalSteps = (newResult && typeof newResult.totalSteps === 'number') ? newResult.totalSteps : 0;
            currentStep = totalSteps;
            isPlaying = false;
            isFinalStaticView = true;
            emit('load');
        }

        function play() {
            if (!result || totalSteps === 0) {
                return;
            }
            if (isPlaying) {
                return;
            }

            clearTimer();
            isPlaying = true;
            isFinalStaticView = false;

            if (currentStep >= totalSteps) {
                currentStep = 0;
                emit('play-restart');
            } else {
                emit('play');
            }

            scheduleNextTick();
        }

        function pause() {
            if (!isPlaying && timerId === null) {
                return;
            }
            clearTimer();
            isPlaying = false;
            emit('pause');
        }

        function nextStep() {
            if (!result || totalSteps === 0 || currentStep >= totalSteps) {
                return;
            }
            clearTimer();
            isPlaying = false;
            isFinalStaticView = false;
            currentStep += 1;
            emit('step-next');
        }

        function prevStep() {
            if (!result || totalSteps === 0 || currentStep <= 0) {
                return;
            }
            clearTimer();
            isPlaying = false;
            isFinalStaticView = false;
            currentStep -= 1;
            emit('step-prev');
        }

        function restart() {
            if (!result) {
                return;
            }
            clearTimer();
            isPlaying = false;
            isFinalStaticView = false;
            currentStep = 0;
            emit('restart');
        }

        function jumpToEnd() {
            if (!result) {
                return;
            }
            clearTimer();
            isPlaying = false;
            isFinalStaticView = true;
            currentStep = totalSteps;
            emit('jump-end');
        }

        function seekTo(stepIndex) {
            if (!result) {
                return;
            }
            clearTimer();
            isPlaying = false;
            isFinalStaticView = false;
            var parsed = Number(stepIndex);
            if (!Number.isFinite(parsed)) {
                return;
            }
            currentStep = Math.max(0, Math.min(Math.round(parsed), totalSteps));
            emit('seek');
        }

        function setSpeed(newSpeedKey) {
            var key = String(newSpeedKey);
            if (!Object.prototype.hasOwnProperty.call(SPEED_DELAYS_MS, key)) {
                key = '1';
            }
            speedKey = key;
            if (isPlaying) {
                scheduleNextTick();
            }
            emit('speed');
        }

        function reset() {
            clearTimer();
            result = null;
            currentStep = 0;
            totalSteps = 0;
            isPlaying = false;
            isFinalStaticView = true;
            emit('reset');
        }

        window.addEventListener('beforeunload', clearTimer);

        return {
            load: load,
            play: play,
            pause: pause,
            nextStep: nextStep,
            prevStep: prevStep,
            restart: restart,
            jumpToEnd: jumpToEnd,
            seekTo: seekTo,
            setSpeed: setSpeed,
            reset: reset,
            getSnapshot: getSnapshot
        };
    }

    global.AlgoVision = global.AlgoVision || {};
    global.AlgoVision.createPlaybackEngine = createPlaybackEngine;
})(window);
