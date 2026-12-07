(function (global) {
    'use strict';

    var activeController = null;

    function readAntiForgeryToken(formElement) {
        var scope = formElement || document;
        var tokenInput = scope.querySelector('input[name="__RequestVerificationToken"]');
        return tokenInput ? tokenInput.value : '';
    }

    function cancelPending() {
        if (activeController) {
            activeController.abort();
            activeController = null;
        }
    }

    async function executeCoinChange(options) {
        var executeUrl = options.executeUrl || '/CoinChange/Execute';
        var targetAmountInput = options.targetAmountInput;
        var denominationsInput = options.denominationsInput;
        var formElement = options.formElement;

        cancelPending();

        var controller = new AbortController();
        activeController = controller;

        var token = readAntiForgeryToken(formElement);
        var headers = {
            'Content-Type': 'application/json; charset=utf-8',
            'Accept': 'application/json'
        };

        if (token) {
            headers['RequestVerificationToken'] = token;
        }

        try {
            var response = await fetch(executeUrl, {
                method: 'POST',
                headers: headers,
                credentials: 'same-origin',
                signal: controller.signal,
                body: JSON.stringify({
                    targetAmountInput: targetAmountInput,
                    denominationsInput: denominationsInput
                })
            });

            if (activeController === controller) {
                activeController = null;
            }

            var contentType = response.headers.get('content-type') || '';
            var isJson = contentType.indexOf('application/json') !== -1;
            var payload = null;

            if (isJson) {
                try {
                    payload = await response.json();
                } catch (_parseErr) {
                    payload = null;
                }
            }

            if (response.ok && payload) {
                return {
                    ok: true,
                    aborted: false,
                    status: response.status,
                    data: payload
                };
            }

            if (response.status === 400 && payload && Array.isArray(payload.validationErrors)) {
                return {
                    ok: false,
                    aborted: false,
                    status: 400,
                    isValidationError: true,
                    data: payload,
                    errorMessage: payload.summaryMessage || 'Please review and correct the highlighted inputs.'
                };
            }

            if (response.status === 400 && !payload) {
                return {
                    ok: false,
                    aborted: false,
                    status: 400,
                    isValidationError: false,
                    errorMessage: 'Your session security token could not be verified. Please refresh the page and try again.'
                };
            }

            var serverMessage = (payload && (payload.message || payload.summaryMessage))
                ? (payload.message || payload.summaryMessage)
                : 'An unexpected server error occurred while executing the algorithm. Please try again.';

            return {
                ok: false,
                aborted: false,
                status: response.status,
                isValidationError: false,
                errorMessage: serverMessage
            };
        } catch (error) {
            if (activeController === controller) {
                activeController = null;
            }

            if (error && error.name === 'AbortError') {
                return {
                    ok: false,
                    aborted: true
                };
            }

            return {
                ok: false,
                aborted: false,
                isNetworkError: true,
                errorMessage: 'Unable to reach the AlgoVision server. Please check your connection and try again.'
            };
        }
    }

    global.AlgoVision = global.AlgoVision || {};
    global.AlgoVision.ApiClient = {
        executeCoinChange: executeCoinChange,
        cancelPending: cancelPending
    };
})(window);
