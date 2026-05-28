// --- FRONT-END ENGINE FOR OGNIB BINGO ---
const API_URL = ""; // Relative URL since it is hosted on the same server

let token = localStorage.getItem("ognib_token") || null;
let currentUser = null;
let roomsList = [];
let playersList = [];

// Simulation State
let simulatedCardNumbers = [];
let activeSimulatedRoom = null;

// DOM Elements
const loginContainer = document.getElementById("login-container");
const appContainer = document.getElementById("app-container");
const loginForm = document.getElementById("login-form");
const loginUsernameInput = document.getElementById("login-username");
const loginPasswordInput = document.getElementById("login-password");
const loginErrorMsg = document.getElementById("login-error");

const userNameDisplay = document.getElementById("user-display-name");
const userRoleDisplay = document.getElementById("user-display-role");
const userBalanceDisplay = document.getElementById("user-display-balance");
const logoutBtn = document.getElementById("btn-logout");

const tabLinks = document.querySelectorAll(".tab-link");
const tabPanes = document.querySelectorAll(".tab-pane");

const toast = document.getElementById("toast");
const toastMessage = document.getElementById("toast-message");

// Start-up Initialisation
document.addEventListener("DOMContentLoaded", () => {
    initApp();
    setupEventListeners();
});

// App Startup checks
async function initApp() {
    if (token) {
        const ok = await fetchUserProfile();
        if (ok) {
            showDashboard();
        } else {
            clearAuth();
            showLogin();
        }
    } else {
        showLogin();
    }
}

function setupEventListeners() {
    // Login Submit
    loginForm.addEventListener("submit", async (e) => {
        e.preventDefault();
        const username = loginUsernameInput.value.trim();
        const password = loginPasswordInput.value;
        
        loginErrorMsg.style.display = "none";
        
        const success = await loginUser(username, password);
        if (success) {
            showDashboard();
        } else {
            loginErrorMsg.style.display = "flex";
        }
    });

    // Logout Click
    logoutBtn.addEventListener("click", () => {
        clearAuth();
        showLogin();
        showToast("Sesión cerrada correctamente", "success");
    });

    // Tab Navigation
    tabLinks.forEach(link => {
        link.addEventListener("click", () => {
            const tabId = link.getAttribute("data-tab");
            switchTab(tabId);
        });
    });

    // Refresh buttons
    document.getElementById("btn-refresh-stats").addEventListener("click", loadDashboardData);
    document.getElementById("btn-refresh-rooms").addEventListener("click", loadRoomsData);
    document.getElementById("btn-refresh-players").addEventListener("click", loadPlayersData);

    // Create Room Submit
    document.getElementById("create-room-form").addEventListener("submit", async (e) => {
        e.preventDefault();
        const name = document.getElementById("room-name").value.trim();
        const price = parseFloat(document.getElementById("room-ticket-price").value);
        const prize = parseFloat(document.getElementById("room-initial-jackpot").value);
        const type = document.getElementById("room-type").value;

        const success = await createBingoRoom(name, price, prize, type);
        if (success) {
            document.getElementById("create-room-form").reset();
            document.getElementById("room-ticket-price").value = "5";
            document.getElementById("room-initial-jackpot").value = "100";
            document.getElementById("room-type").value = "Pública";
            loadRoomsData();
            loadDashboardData();
        }
    });

    // Simulator selection changed
    document.getElementById("sim-room-select").addEventListener("change", (e) => {
        const roomId = parseInt(e.target.value);
        selectRoomForSimulation(roomId);
    });

    // Buy ticket & Play
    document.getElementById("btn-buy-and-play").addEventListener("click", executeBingoSimulation);

    // Close game result banner
    document.getElementById("btn-close-result").addEventListener("click", () => {
        document.getElementById("game-result-banner").style.display = "none";
        resetSimulationDisplay();
    });
}

// Authentication & Profile loading
async function loginUser(username, password) {
    try {
        const response = await fetch(`${API_URL}/api/auth/login`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ NombreUsuario: username, Contrasena: password })
        });
        
        if (!response.ok) return false;
        
        const data = await response.json();
        token = data.token;
        currentUser = data.user;
        
        localStorage.setItem("ognib_token", token);
        updateUserHeader();
        return true;
    } catch (err) {
        console.error("Login error:", err);
        return false;
    }
}

async function fetchUserProfile() {
    try {
        const response = await fetch(`${API_URL}/api/auth/profile`, {
            headers: { "Authorization": `Bearer ${token}` }
        });
        
        if (!response.ok) return false;
        
        currentUser = await response.json();
        updateUserHeader();
        return true;
    } catch (err) {
        console.error("Fetch profile error:", err);
        return false;
    }
}

function clearAuth() {
    token = null;
    currentUser = null;
    localStorage.removeItem("ognib_token");
}

function showLogin() {
    loginContainer.style.display = "flex";
    appContainer.style.display = "none";
}

function showDashboard() {
    loginContainer.style.display = "none";
    appContainer.style.display = "flex";
    
    // Load data
    loadDashboardData();
}

function updateUserHeader() {
    if (!currentUser) return;
    userNameDisplay.textContent = currentUser.nombreUsuario;
    userBalanceDisplay.textContent = new Intl.NumberFormat('es-US').format(currentUser.saldo) + " ogcoins";
    
    // Set role badge
    if (currentUser.rol && currentUser.rol.nombre) {
        userRoleDisplay.textContent = currentUser.rol.nombre;
    } else {
        userRoleDisplay.textContent = currentUser.roleId === 1 ? "Admin" : "Usuario";
    }
}

// Global Tab switcher
function switchTab(tabId) {
    tabLinks.forEach(link => {
        if (link.getAttribute("data-tab") === tabId) {
            link.classList.add("active");
        } else {
            link.classList.remove("active");
        }
    });

    tabPanes.forEach(pane => {
        if (pane.id === tabId) {
            pane.classList.add("active");
            // Tab-specific trigger loads
            if (tabId === "tab-dashboard") loadDashboardData();
            if (tabId === "tab-rooms") loadRoomsData();
            if (tabId === "tab-players") loadPlayersData();
            if (tabId === "tab-simulator") loadSimulatorData();
        } else {
            pane.classList.remove("active");
        }
    });
}

// Global Tab Trigger from HTML bindings
window.switchTab = switchTab;

// Statistics and lists fetchers
async function loadDashboardData() {
    await Promise.all([
        fetchRooms(),
        fetchPlayers()
    ]);
    
    document.getElementById("stat-total-rooms").textContent = roomsList.length;
    document.getElementById("stat-total-players").textContent = playersList.length;
    
    // Calculate total jackpot
    const totalJackpot = roomsList
        .filter(r => r.tipoPartida.nombre === "Pública" && r.estado !== "Finalizada")
        .reduce((sum, r) => sum + r.premio, 0);
        
    document.getElementById("stat-total-jackpot").textContent = new Intl.NumberFormat('es-US').format(totalJackpot) + " ogcoins";
}

async function loadRoomsData() {
    await fetchRooms();
    renderRoomsGrid();
}

async function loadPlayersData() {
    await fetchPlayers();
    renderPlayersTable();
}

async function loadSimulatorData() {
    await fetchRooms();
    renderSimulatorDropdown();
    generateBingoCard();
}

// Fetchers querying backend REST APIs
async function fetchRooms() {
    try {
        const response = await fetch(`${API_URL}/api/partidas`, {
            headers: { "Authorization": `Bearer ${token}` }
        });
        if (response.ok) {
            roomsList = await response.json();
        }
    } catch (err) {
        console.error("Fetch rooms failed:", err);
        showToast("Error al obtener salas del servidor.", "danger");
    }
}

async function fetchPlayers() {
    try {
        const response = await fetch(`${API_URL}/api/auth/users`, {
            headers: { "Authorization": `Bearer ${token}` }
        });
        if (response.ok) {
            playersList = await response.json();
        }
    } catch (err) {
        console.error("Fetch players failed:", err);
        showToast("Error al obtener lista de jugadores.", "danger");
    }
}

async function createBingoRoom(nombre, precioCarton, premio, tipo) {
    try {
        const response = await fetch(`${API_URL}/api/partidas`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Authorization": `Bearer ${token}`
            },
            body: JSON.stringify({ Nombre: nombre, PrecioCarton: precioCarton, Premio: premio, Tipo: tipo })
        });

        if (response.ok) {
            showToast("¡Sala de Bingo creada exitosamente!", "success");
            return true;
        } else {
            const errorObj = await response.json();
            showToast(errorObj.message || "Error al crear la sala.", "danger");
            return false;
        }
    } catch (err) {
        console.error("Create room error:", err);
        showToast("Error de conexión al crear sala.", "danger");
        return false;
    }
}

// UI Render Helpers
function renderRoomsGrid() {
    const grid = document.getElementById("rooms-grid");
    grid.innerHTML = "";

    if (roomsList.length === 0) {
        grid.innerHTML = `<div class="glass-card" style="padding: 20px; text-align: center; grid-column: 1/-1;">No hay salas de juego activas.</div>`;
        return;
    }

    roomsList.forEach(room => {
        const card = document.createElement("div");
        card.className = "glass-card room-card";
        
        let badgeClass = "status-waiting";
        if (room.estado === "Jugando") badgeClass = "status-playing";
        if (room.estado === "Finalizada") badgeClass = "status-finished";

        const priceFormatted = new Intl.NumberFormat('es-US').format(room.precioCarton) + " ogcoins";
        const prizeFormatted = new Intl.NumberFormat('es-US').format(room.premio) + " ogcoins";

        card.innerHTML = `
            <div class="room-card-header">
                <h4>${room.nombre}</h4>
                <span class="room-badge-status ${badgeClass}">${room.estado}</span>
            </div>
            <div class="room-card-body">
                <div class="room-card-row">
                    <span>Costo Cartón:</span>
                    <strong>${priceFormatted}</strong>
                </div>
                <div class="room-card-row">
                    <span>Premio Acumulado:</span>
                    <strong class="text-success">${prizeFormatted}</strong>
                </div>
                <div class="room-card-row">
                    <span>Creado por:</span>
                    <strong>${room.creador ? room.creador.nombreUsuario : 'Sistema'}</strong>
                </div>
                <div class="room-card-row">
                    <span>Tipo de Sala:</span>
                    <span class="badge" style="background: rgba(236, 72, 153, 0.1); color: var(--color-secondary);">${room.tipoPartida ? room.tipoPartida.nombre : 'Pública'}</span>
                </div>
            </div>
            ${room.estado !== "Finalizada" ? `<button class="btn-primary btn-sm w-100" onclick="playInRoom(${room.id})"><i class="fa-solid fa-play"></i> Jugar</button>` : ''}
        `;
        grid.appendChild(card);
    });
}

function playInRoom(roomId) {
    switchTab("tab-simulator");
    // Pre-select the room in dropdown
    setTimeout(() => {
        const select = document.getElementById("sim-room-select");
        select.value = roomId;
        selectRoomForSimulation(roomId);
    }, 100);
}
window.playInRoom = playInRoom;

function renderPlayersTable() {
    const tbody = document.querySelector("#players-table tbody");
    tbody.innerHTML = "";

    playersList.forEach(player => {
        const tr = document.createElement("tr");
        const balanceFormatted = new Intl.NumberFormat('es-US').format(player.saldo) + " ogcoins";
        
        tr.innerHTML = `
            <td>${player.id}</td>
            <td><strong>${player.nombreUsuario}</strong></td>
            <td>${player.correo}</td>
            <td class="text-success" style="font-weight: 600;">${balanceFormatted}</td>
            <td><span class="badge">${player.rol ? player.rol.nombre : 'Usuario'}</span></td>
        `;
        tbody.appendChild(tr);
    });
}

function renderSimulatorDropdown() {
    const select = document.getElementById("sim-room-select");
    const currentValue = select.value;
    
    select.innerHTML = '<option value="" disabled>-- Elige una Sala --</option>';
    
    const activeRooms = roomsList.filter(r => r.estado !== "Finalizada");
    
    if (activeRooms.length === 0) {
        select.innerHTML += '<option value="" disabled>No hay salas activas abiertas</option>';
        return;
    }

    activeRooms.forEach(room => {
        const opt = document.createElement("option");
        opt.value = room.id;
        opt.textContent = `${room.nombre} (Cartón: ${room.precioCarton.toFixed(0)} ogcoins)`;
        select.appendChild(opt);
    });

    if (currentValue && activeRooms.some(r => r.id === parseInt(currentValue))) {
        select.value = currentValue;
    } else {
        select.selectedIndex = 0;
        document.getElementById("sim-room-details").style.display = "none";
        document.getElementById("btn-buy-and-play").disabled = true;
    }
}

function selectRoomForSimulation(roomId) {
    activeSimulatedRoom = roomsList.find(r => r.id === roomId);
    if (!activeSimulatedRoom) return;

    const detailsBox = document.getElementById("sim-room-details");
    detailsBox.style.display = "flex";

    document.getElementById("sim-detail-price").textContent = new Intl.NumberFormat('es-US').format(activeSimulatedRoom.precioCarton) + " ogcoins";
    document.getElementById("sim-detail-jackpot").textContent = new Intl.NumberFormat('es-US').format(activeSimulatedRoom.premio) + " ogcoins";
    document.getElementById("sim-detail-status").textContent = activeSimulatedRoom.estado;

    const playBtn = document.getElementById("btn-buy-and-play");
    
    if (currentUser.saldo < activeSimulatedRoom.precioCarton) {
        playBtn.disabled = true;
        playBtn.innerHTML = '<i class="fa-solid fa-triangle-exclamation"></i> Saldo Insuficiente';
    } else {
        playBtn.disabled = false;
        playBtn.innerHTML = '<i class="fa-solid fa-ticket"></i> Comprar Cartón y Jugar';
    }
}

// Generate an authentic Bingo card model (5x5, columns B-I-N-G-O)
function generateBingoCard() {
    const grid = document.getElementById("bingo-card-grid");
    grid.innerHTML = "";

    // Columns: B (1-15), I (16-30), N (31-45), G (46-60), O (61-75)
    const ranges = [
        { letter: 'B', min: 1, max: 15 },
        { letter: 'I', min: 16, max: 30 },
        { letter: 'N', min: 31, max: 45 },
        { letter: 'G', min: 46, max: 60 },
        { letter: 'O', min: 61, max: 75 }
    ];

    // Build headers row
    ranges.forEach(r => {
        const headerCell = document.createElement("div");
        headerCell.className = "bingo-cell header";
        headerCell.textContent = r.letter;
        grid.appendChild(headerCell);
    });

    // Populate numbers for each row/column
    const columns = [];
    ranges.forEach(r => {
        const numbers = [];
        while (numbers.length < 5) {
            const num = Math.floor(Math.random() * (r.max - r.min + 1)) + r.min;
            if (!numbers.includes(num)) {
                numbers.push(num);
            }
        }
        numbers.sort((a,b) => a - b);
        columns.push(numbers);
    });

    simulatedCardNumbers = [];
    // Render cells in standard CSS grid layout (row by row)
    for (let r = 0; r < 5; r++) {
        for (let c = 0; c < 5; c++) {
            const cell = document.createElement("div");
            
            // Middle cell is FREE
            if (r === 2 && c === 2) {
                cell.className = "bingo-cell free";
                cell.textContent = "FREE";
            } else {
                const value = columns[c][r];
                cell.className = "bingo-cell";
                cell.textContent = value;
                cell.id = `cell-val-${value}`;
                simulatedCardNumbers.push(value);
            }
            grid.appendChild(cell);
        }
    }
}

// BINGO LOTTERY DRAW SIMULATION FLOW
async function executeBingoSimulation() {
    if (!activeSimulatedRoom) return;

    const playBtn = document.getElementById("btn-buy-and-play");
    const cage = document.getElementById("bingo-cage");

    // Disable triggers
    playBtn.disabled = true;
    playBtn.textContent = "Procesando compra...";
    
    try {
        const response = await fetch(`${API_URL}/api/partidas/${activeSimulatedRoom.id}/buy`, {
            method: "POST",
            headers: { "Authorization": `Bearer ${token}` }
        });

        if (!response.ok) {
            const err = await response.json();
            showToast(err.message || "Error al comprar cartón.", "danger");
            selectRoomForSimulation(activeSimulatedRoom.id);
            return;
        }

        const gameResult = await response.json();

        // 1. Deduct ticket price immediately from header visually to feel fast
        currentUser.saldo -= activeSimulatedRoom.precioCarton;
        updateUserHeader();

        // 2. Start cage spin visual
        cage.classList.add("spinning");
        playBtn.textContent = "Sorteando Bolas...";

        // 3. Draw balls with delay
        resetBallsDisplay();
        
        const balls = gameResult.bolasCantadas; // Expect array of 3 numbers
        
        for (let i = 0; i < balls.length; i++) {
            await delay(1200); // 1.2 second delay per ball
            revealBall(i + 1, balls[i]);
            
            // Check if ball number matches a number on our visual ticket
            const ticketCell = document.getElementById(`cell-val-${balls[i]}`);
            if (ticketCell) {
                ticketCell.classList.add("matched");
            }
        }

        // 4. Reveal final game outcome
        await delay(1000);
        cage.classList.remove("spinning");
        revealGameResult(gameResult);

        // 5. Refresh user stats & database values
        await fetchUserProfile();
        loadDashboardData();

    } catch (err) {
        console.error("Game loop error:", err);
        showToast("Error de conexión durante el juego.", "danger");
        cage.classList.remove("spinning");
        selectRoomForSimulation(activeSimulatedRoom.id);
    }
}

// Helpers for the draw animations
function delay(ms) {
    return new Promise(resolve => setTimeout(resolve, ms));
}

function resetBallsDisplay() {
    for (let i = 1; i <= 3; i++) {
        const ball = document.getElementById(`ball-${i}`);
        ball.classList.remove("pop");
        ball.textContent = "--";
    }
}

function revealBall(slotId, number) {
    const ball = document.getElementById(`ball-${slotId}`);
    ball.textContent = number;
    ball.classList.add("pop");
    
    // Play light trigger beep (optional/web audio API can be added later)
    showToast(`¡Bola número ${number} cantada!`, "info");
}

function revealGameResult(gameResult) {
    const banner = document.getElementById("game-result-banner");
    const container = banner.querySelector(".result-content");
    const title = document.getElementById("result-title");
    const message = document.getElementById("result-message");
    const iconContainer = document.getElementById("result-icon-container");

    if (gameResult.ganador) {
        container.className = "result-content winner animate-pop";
        title.textContent = "¡BINGO!";
        iconContainer.innerHTML = '<i class="fa-solid fa-trophy"></i>';
        
        const prizeFormatted = new Intl.NumberFormat('es-US').format(gameResult.premioGanado) + " ogcoins";
        message.textContent = `¡Felicitaciones! Has ganado el Jackpot acumulado de ${prizeFormatted}.`;
        showToast("¡Enhorabuena, has ganado!", "success");
    } else {
        container.className = "result-content loser animate-pop";
        title.textContent = "Sin Premio";
        iconContainer.innerHTML = '<i class="fa-solid fa-circle-xmark"></i>';
        message.textContent = "No lograste completar los números de la línea de juego. ¡Sigue intentando!";
        showToast("No has ganado premio esta vez.", "danger");
    }

    banner.style.display = "flex";
}

function resetSimulationDisplay() {
    resetBallsDisplay();
    generateBingoCard();
    if (activeSimulatedRoom) {
        selectRoomForSimulation(activeSimulatedRoom.id);
    }
}

// Toast notification helper
function showToast(message, type = "info") {
    toastMessage.textContent = message;
    toast.className = "toast"; // Reset
    
    if (type === "success") toast.classList.add("success");
    if (type === "danger") toast.classList.add("danger");
    
    toast.classList.add("show");
    
    setTimeout(() => {
        toast.classList.remove("show");
    }, 3000);
}
window.showToast = showToast;
