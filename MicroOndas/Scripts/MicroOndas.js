(function () {
    "use strict";

    var token = sessionStorage.getItem("microwave_token");
    var programs = [];
    var selectedProgramId = null;
    var editingProgramId = null;
    var authMode = "login";
    var statusTimer = null;
    var statusPending = false;

    var elements = {};

    document.addEventListener("DOMContentLoaded", function () {
        cacheElements();
        bindEvents();
        initialize();
    });

    function cacheElements() {
        ["application", "apiStatus", "credentialsButton", "logoutButton", "displayProgram", "stateText",
            "displayTime", "displayPower", "displayCharacter", "timeInput", "powerInput", "addTimeButton",
            "startButton", "pauseButton", "clearButton", "manualButton", "newProgramButton", "programList",
            "programDetails", "heatingString", "doorGlow", "message", "authModal", "authForm", "authTitle",
            "authHelp", "authUsername", "authPassword", "authSubmitButton", "authCancelButton", "programModal",
            "programForm", "programModalTitle", "programName", "programFood", "programTime", "programPower",
            "programCharacter", "programInstructions", "programCancelButton"].forEach(function (id) {
                elements[id] = document.getElementById(id);
            });
    }

    function bindEvents() {
        document.querySelectorAll("[data-number]").forEach(function (button) {
            button.addEventListener("click", function () { pressNumber(button.getAttribute("data-number")); });
        });
        elements.timeInput.addEventListener("input", previewManualTime);
        elements.powerInput.addEventListener("input", previewManualPower);
        elements.startButton.addEventListener("click", startHeating);
        elements.addTimeButton.addEventListener("click", addThirtySeconds);
        elements.pauseButton.addEventListener("click", pauseOrCancel);
        elements.clearButton.addEventListener("click", clearOrCancel);
        elements.manualButton.addEventListener("click", selectManual);
        elements.newProgramButton.addEventListener("click", function () { openProgramModal(null); });
        elements.credentialsButton.addEventListener("click", function () { openAuthModal(token ? "configure" : "login"); });
        elements.logoutButton.addEventListener("click", logout);
        elements.authForm.addEventListener("submit", submitAuth);
        elements.authCancelButton.addEventListener("click", closeAuthModal);
        elements.programForm.addEventListener("submit", saveProgram);
        elements.programCancelButton.addEventListener("click", closeProgramModal);
    }

    async function initialize() {
        try {
            var setup = await api("/api/auth/setup-status", { anonymous: true });
            if (!setup.configured) {
                openAuthModal("setup");
                return;
            }

            if (token) {
                try {
                    await api("/api/auth/status");
                    await authenticatedReady();
                    return;
                } catch (_) {
                    clearToken();
                }
            }
            openAuthModal("login");
        } catch (error) {
            showMessage(error.message, true);
            setAuthenticated(false);
        }
    }

    async function authenticatedReady() {
        setAuthenticated(true);
        closeAuthModal();
        await Promise.all([loadPrograms(), refreshStatus()]);
    }

    async function submitAuth(event) {
        event.preventDefault();
        var username = elements.authUsername.value.trim();
        var password = elements.authPassword.value;
        try {
            elements.authSubmitButton.disabled = true;
            if (authMode === "setup" || authMode === "configure") {
                await api("/api/auth/configure", {
                    method: "POST",
                    body: { username: username, password: password },
                    anonymous: authMode === "setup"
                });
                showMessage("Credenciais configuradas com segurança.");
            }

            var result = await api("/api/auth/token", {
                method: "POST",
                body: { username: username, password: password },
                anonymous: true
            });
            token = result.token;
            sessionStorage.setItem("microwave_token", token);
            elements.authPassword.value = "";
            await authenticatedReady();
        } catch (error) {
            showMessage(error.message, true);
        } finally {
            elements.authSubmitButton.disabled = false;
        }
    }

    function openAuthModal(mode) {
        authMode = mode;
        var setup = mode === "setup";
        var configure = mode === "configure";
        elements.authTitle.textContent = setup ? "Configurar acesso" : (configure ? "Alterar credenciais" : "Entrar");
        elements.authHelp.textContent = setup
            ? "Crie o usuário que protegerá todas as funções da API. A senha deve ter ao menos 8 caracteres."
            : (configure ? "Informe o novo usuário e senha. A sessão atual autoriza esta alteração." : "Autentique-se para habilitar o micro-ondas e os programas.");
        elements.authSubmitButton.textContent = setup ? "Configurar e entrar" : (configure ? "Salvar e entrar" : "Entrar");
        elements.authCancelButton.classList.toggle("hidden", setup);
        elements.authModal.classList.add("open");
        setTimeout(function () { elements.authUsername.focus(); }, 0);
    }

    function closeAuthModal() {
        if (authMode !== "setup") elements.authModal.classList.remove("open");
    }

    function logout() {
        stopStatusPolling();
        clearToken();
        setAuthenticated(false);
        openAuthModal("login");
    }

    function clearToken() {
        token = null;
        sessionStorage.removeItem("microwave_token");
    }

    function setAuthenticated(authenticated) {
        elements.application.classList.toggle("is-locked", !authenticated);
        elements.application.setAttribute("aria-busy", authenticated ? "false" : "true");
        elements.apiStatus.className = "status-chip " + (authenticated ? "online" : "offline");
        elements.apiStatus.innerHTML = "<span></span>" + (authenticated ? "API autenticada" : "API não autenticada");
        elements.logoutButton.classList.toggle("hidden", !authenticated);
        elements.credentialsButton.textContent = authenticated ? "Credenciais" : "Entrar";
    }

    async function loadPrograms() {
        programs = await api("/api/programs");
        renderPrograms();
    }

    function renderPrograms() {
        elements.programList.innerHTML = "";
        programs.forEach(function (program) {
            var item = document.createElement("article");
            item.className = "program-item" + (program.isCustom ? " custom" : "") +
                (selectedProgramId === program.id ? " selected" : "");
            item.tabIndex = 0;
            var top = document.createElement("div");
            top.className = "program-top";
            var name = document.createElement("span");
            name.className = "program-name";
            name.textContent = program.name;
            var badge = document.createElement("span");
            badge.className = "badge";
            badge.textContent = program.isCustom ? "Customizado" : "Predefinido";
            top.appendChild(name);
            top.appendChild(badge);
            var meta = document.createElement("div");
            meta.className = "program-meta";
            meta.textContent = program.food + " • " + formatTime(program.timeSeconds) + " • Potência " + program.power;
            item.appendChild(top);
            item.appendChild(meta);
            item.addEventListener("click", function () { selectProgram(program.id); });
            item.addEventListener("keydown", function (event) {
                if (event.key === "Enter" || event.key === " ") { event.preventDefault(); selectProgram(program.id); }
            });

            if (program.isCustom) {
                var actions = document.createElement("div");
                actions.className = "program-actions";
                var edit = document.createElement("button");
                edit.type = "button"; edit.textContent = "Editar";
                edit.addEventListener("click", function (event) { event.stopPropagation(); openProgramModal(program); });
                var remove = document.createElement("button");
                remove.type = "button"; remove.className = "delete"; remove.textContent = "Excluir";
                remove.addEventListener("click", function (event) { event.stopPropagation(); deleteProgram(program); });
                actions.appendChild(edit); actions.appendChild(remove); item.appendChild(actions);
            }
            elements.programList.appendChild(item);
        });
    }

    async function selectProgram(id) {
        var status = await refreshStatus();
        if (status.state === "Heating" || status.state === "Paused") {
            showMessage("Cancele o aquecimento atual antes de trocar o programa.", true); return;
        }
        var program = programs.find(function (item) { return item.id === id; });
        if (!program) return;
        selectedProgramId = id;
        elements.timeInput.value = program.timeSeconds;
        elements.powerInput.value = program.power;
        elements.timeInput.disabled = true;
        elements.powerInput.disabled = true;
        elements.manualButton.classList.remove("selected");
        renderPrograms();
        renderSelectedProgram(program);
    }

    async function selectManual() {
        var status = await refreshStatus();
        if (status.state === "Heating" || status.state === "Paused") {
            showMessage("Cancele o aquecimento atual antes de trocar para o modo manual.", true); return;
        }
        selectedProgramId = null;
        elements.timeInput.disabled = false;
        elements.powerInput.disabled = false;
        elements.timeInput.value = "";
        elements.powerInput.value = "";
        elements.manualButton.classList.add("selected");
        elements.programDetails.textContent = "Informe tempo e potência, ou pressione Iniciar sem preencher nada para o início rápido de 30 segundos na potência 10.";
        elements.displayProgram.textContent = "Manual";
        elements.displayPower.textContent = "Potência 10";
        elements.displayCharacter.textContent = "Caractere .";
        elements.displayTime.textContent = "00:00";
        renderPrograms();
    }

    function renderSelectedProgram(program) {
        elements.displayProgram.textContent = program.name;
        elements.displayPower.textContent = "Potência " + program.power;
        elements.displayCharacter.textContent = "Caractere " + program.heatingCharacter;
        elements.displayTime.textContent = formatTime(program.timeSeconds);
        elements.programDetails.innerHTML = "";
        appendDetail("Programa", program.name);
        appendDetail("Alimento", program.food);
        appendDetail("Instruções", program.instructions || "Sem instruções complementares.");
    }

    function appendDetail(label, value) {
        var strong = document.createElement("strong");
        strong.textContent = label + ": ";
        elements.programDetails.appendChild(strong);
        elements.programDetails.appendChild(document.createTextNode(value));
        elements.programDetails.appendChild(document.createElement("br"));
    }

    function pressNumber(number) {
        if (selectedProgramId || elements.timeInput.disabled) return;
        var value = (elements.timeInput.value || "") + number;
        elements.timeInput.value = value.slice(0, 3);
        previewManualTime();
    }

    function previewManualTime() {
        if (!selectedProgramId) elements.displayTime.textContent = formatTime(Number(elements.timeInput.value || 0));
    }

    function previewManualPower() {
        if (!selectedProgramId) elements.displayPower.textContent = "Potência " + (elements.powerInput.value || "10");
    }

    async function startHeating() {
        try {
            var status = await api("/api/heating/status");
            var request = {};
            if (status.state !== "Paused" && status.state !== "Heating") {
                if (selectedProgramId) request.programId = selectedProgramId;
                else {
                    if (elements.timeInput.value !== "") request.timeSeconds = Number(elements.timeInput.value);
                    if (elements.powerInput.value !== "") request.power = Number(elements.powerInput.value);
                }
            }
            renderSnapshot(await api("/api/heating/start", { method: "POST", body: request }));
        } catch (error) { showMessage(error.message, true); }
    }

    async function addThirtySeconds() {
        try {
            var status = await api("/api/heating/status");
            if (status.state === "Stopped" || status.state === "Completed") {
                if (selectedProgramId) await startHeating();
                else {
                    elements.timeInput.value = 30; elements.powerInput.value = 10; await startHeating();
                }
                return;
            }
            if (status.state === "Paused") { await startHeating(); return; }
            renderSnapshot(await api("/api/heating/add-30-seconds", { method: "POST" }));
        } catch (error) { showMessage(error.message, true); }
    }

    async function pauseOrCancel() {
        try {
            var snapshot = await api("/api/heating/pause-cancel", { method: "POST" });
            renderSnapshot(snapshot);
            if (snapshot.state === "Stopped") resetManualInterface();
        } catch (error) { showMessage(error.message, true); }
    }

    function resetManualInterface() {
        selectedProgramId = null;
        elements.timeInput.disabled = false;
        elements.powerInput.disabled = false;
        elements.timeInput.value = "";
        elements.powerInput.value = "";
        elements.manualButton.classList.add("selected");
        elements.displayProgram.textContent = "Manual";
        elements.displayPower.textContent = "Potência 10";
        elements.displayCharacter.textContent = "Caractere .";
        elements.programDetails.textContent = "Modo manual selecionado. Informe tempo e potência ou utilize o início rápido.";
        renderPrograms();
    }

    async function clearOrCancel() {
        try {
            var status = await api("/api/heating/status");
            if (status.state === "Heating") return;
            if (status.state === "Paused") renderSnapshot(await api("/api/heating/cancel", { method: "POST" }));
            await selectManual();
            elements.heatingString.textContent = "Aguardando início do aquecimento...";
        } catch (error) { showMessage(error.message, true); }
    }

    async function refreshStatus() {
        var snapshot = await api("/api/heating/status");
        renderSnapshot(snapshot);
        return snapshot;
    }

    function renderSnapshot(snapshot) {
        elements.stateText.textContent = stateLabel(snapshot.state);
        elements.displayTime.textContent = formatTime(snapshot.remainingSeconds);
        elements.displayPower.textContent = "Potência " + snapshot.power;
        elements.displayProgram.textContent = snapshot.programName || "Manual";
        elements.displayCharacter.textContent = "Caractere " + snapshot.heatingCharacter;
        elements.heatingString.textContent = snapshot.heatingString || "Aguardando início do aquecimento...";
        elements.addTimeButton.disabled = snapshot.state === "Heating" && !snapshot.canAddTime;
        elements.doorGlow.classList.toggle("on", snapshot.state === "Heating");
        if (snapshot.state === "Heating") startStatusPolling(); else stopStatusPolling();
        changeInputMode(snapshot.state === "Heating");
    }

    function changeInputMode(disabled) {
        elements.timeInput.disabled = disabled;
        elements.powerInput.disabled = disabled;
    }

    function startStatusPolling() {
        if (statusTimer) return;
        statusTimer = setInterval(async function () {
            if (statusPending) return;
            statusPending = true;
            try { renderSnapshot(await api("/api/heating/status")); }
            catch (error) { stopStatusPolling(); showMessage(error.message, true); }
            finally { statusPending = false; }
        }, 1000);
    }

    function stopStatusPolling() {
        if (statusTimer) clearInterval(statusTimer);
        statusTimer = null;
    }

    function openProgramModal(program) {
        editingProgramId = program ? program.id : null;
        elements.programModalTitle.textContent = program ? "Editar programa" : "Novo programa";
        elements.programName.value = program ? program.name : "";
        elements.programFood.value = program ? program.food : "";
        elements.programTime.value = program ? program.timeSeconds : "";
        elements.programPower.value = program ? program.power : "";
        elements.programCharacter.value = program ? program.heatingCharacter : "";
        elements.programInstructions.value = program ? (program.instructions || "") : "";
        elements.programModal.classList.add("open");
    }

    function closeProgramModal() { elements.programModal.classList.remove("open"); }

    async function saveProgram(event) {
        console.log(editingProgramId, 'editingProgramId');
        event.preventDefault();
        var body = {
            name: elements.programName.value.trim(), food: elements.programFood.value.trim(),
            timeSeconds: Number(elements.programTime.value), power: Number(elements.programPower.value),
            heatingCharacter: elements.programCharacter.value, instructions: elements.programInstructions.value.trim()
        };
        try {
            await api("/api/programs" + (editingProgramId ? "/" + encodeURIComponent(editingProgramId) : ""), {
                method: editingProgramId ? "PUT" : "POST", body: body
            });
            closeProgramModal(); await loadPrograms(); showMessage("Programa salvo com sucesso.");
        } catch (error) { showMessage(error.message, true); }
    }

    async function deleteProgram(program) {
        if (!window.confirm("Excluir o programa customizado “" + program.name + "”?")) return;
        try {
            await api("/api/programs/" + encodeURIComponent(program.id), { method: "DELETE" });
            if (selectedProgramId === program.id) await selectManual();
            await loadPrograms(); showMessage("Programa excluído.");
        } catch (error) { showMessage(error.message, true); }
    }

    async function api(url, options) {
        options = options || {};
        var headers = { "Accept": "application/json" };
        if (options.body !== undefined) headers["Content-Type"] = "application/json";
        if (!options.anonymous && token) headers.Authorization = "Bearer " + token;
        var response = await fetch(url, {
            method: options.method || "GET", headers: headers,
            body: options.body === undefined ? undefined : JSON.stringify(options.body)
        });
        var payload;
        try { payload = await response.json(); } catch (_) { payload = null; }
        if (!response.ok || !payload || !payload.success) {
            if (response.status === 401 && !options.anonymous) {
                clearToken(); setAuthenticated(false); openAuthModal("login");
            }
            throw new Error(payload && payload.error ? payload.error.message : "Não foi possível comunicar com a API.");
        }
        return payload.data;
    }

    function stateLabel(state) {
        return { Stopped: "Parado", Heating: "Aquecendo", Paused: "Pausado", Completed: "Concluído" }[state] || state;
    }

    function formatTime(totalSeconds) {
        totalSeconds = Math.max(0, Number(totalSeconds) || 0);
        return String(Math.floor(totalSeconds / 60)).padStart(2, "0") + ":" + String(totalSeconds % 60).padStart(2, "0");
    }

    function showMessage(text, isError) {
        elements.message.textContent = text;
        elements.message.className = "toast" + (isError ? " error" : "");
        clearTimeout(showMessage.timer);
        showMessage.timer = setTimeout(function () { elements.message.classList.add("hidden"); }, 4500);
    }
}());
