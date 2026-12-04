document.addEventListener('DOMContentLoaded', () => {
    // 1. Mock Station Data
    const stations = [
        "New Delhi (NDLS)", "Mumbai Central (MMCT)", "Bengaluru City (SBC)", 
        "Chennai Central (MAS)", "Howrah Junction (HWH)", "Hyderabad Deccan (HYB)",
        "Pune Junction (PUNE)", "Ahmedabad Junction (ADI)", "Jaipur Junction (JP)",
        "Lucknow Charbagh (LKO)", "Kanpur Central (CNB)", "Bhopal Junction (BPL)"
    ];

    // 2. Autocomplete Functionality
    const setupAutocomplete = (inputId, listId) => {
        const input = document.getElementById(inputId);
        const list = document.getElementById(listId);

        input.addEventListener('input', function() {
            const val = this.value.toLowerCase();
            list.innerHTML = '';
            if (!val) {
                list.style.display = 'none';
                return;
            }
            
            const filtered = stations.filter(station => station.toLowerCase().includes(val));
            
            if (filtered.length > 0) {
                filtered.forEach(station => {
                    const div = document.createElement('div');
                    div.classList.add('autocomplete-item');
                    div.innerHTML = station.replace(new RegExp(`(${val})`, 'gi'), '<strong>$1</strong>');
                    div.addEventListener('click', function() {
                        input.value = station;
                        list.style.display = 'none';
                    });
                    list.appendChild(div);
                });
                list.style.display = 'block';
            } else {
                list.style.display = 'none';
            }
        });

        document.addEventListener('click', function(e) {
            if (e.target !== input) {
                list.style.display = 'none';
            }
        });
    };

    setupAutocomplete('fromStation', 'fromList');
    setupAutocomplete('toStation', 'toList');

    // 3. Swap Stations
    const swapBtn = document.getElementById('swapBtn');
    swapBtn.addEventListener('click', () => {
        const fromInput = document.getElementById('fromStation');
        const toInput = document.getElementById('toStation');
        const temp = fromInput.value;
        fromInput.value = toInput.value;
        toInput.value = temp;
    });

    // 4. Custom Date Picker Logic
    const dateInput = document.getElementById('journeyDate');
    const hiddenDateInput = document.getElementById('hiddenDate');
    const calendarPopup = document.getElementById('calendarPopup');
    const monthYearDisplay = document.getElementById('monthYearDisplay');
    const calendarGrid = document.getElementById('calendarGrid');
    const prevMonthBtn = document.getElementById('prevMonth');
    const nextMonthBtn = document.getElementById('nextMonth');

    let currentDate = new Date();
    let currentMonth = currentDate.getMonth();
    let currentYear = currentDate.getFullYear();
    let selectedDate = null;

    const months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    const holidays = {
        "11-8": { icon: "🪔", label: "Diwali" },
        "11-11": { icon: "🎆", label: "Bhai Dooj" },
        "11-15": { icon: "🌅", label: "Chhath" }
    };

    function renderCalendar(month, year) {
        calendarGrid.innerHTML = '';
        monthYearDisplay.textContent = `${months[month]} ${year}`;

        const firstDay = new Date(year, month, 1).getDay();
        const daysInMonth = new Date(year, month + 1, 0).getDate();
        let startingDay = firstDay === 0 ? 6 : firstDay - 1;

        for (let i = 0; i < startingDay; i++) {
            const emptyDiv = document.createElement('div');
            calendarGrid.appendChild(emptyDiv);
        }

        for (let i = 1; i <= daysInMonth; i++) {
            const dayDiv = document.createElement('div');
            dayDiv.classList.add('calendar-day');
            dayDiv.textContent = i;
            
            const dateString = `${year}-${String(month + 1).padStart(2, '0')}-${String(i).padStart(2, '0')}`;
            const todayString = `${currentDate.getFullYear()}-${String(currentDate.getMonth() + 1).padStart(2, '0')}-${String(currentDate.getDate()).padStart(2, '0')}`;

            if (new Date(dateString) < new Date(todayString).setHours(0,0,0,0)) {
                dayDiv.classList.add('disabled');
            } else {
                if (Math.random() > 0.2) { 
                    const dot = document.createElement('span');
                    dot.classList.add('dot');
                    dayDiv.appendChild(dot);
                }
            }

            if (dateString === todayString) dayDiv.classList.add('today');
            if (selectedDate === dateString) dayDiv.classList.add('selected');

            const holidayKey = `${month + 1}-${i}`;
            if (holidays[holidayKey]) {
                const iconSpan = document.createElement('span');
                iconSpan.classList.add('holiday-icon');
                iconSpan.textContent = holidays[holidayKey].icon;
                
                const labelSpan = document.createElement('span');
                labelSpan.classList.add('calendar-holiday-label');
                labelSpan.textContent = holidays[holidayKey].label;
                
                dayDiv.appendChild(iconSpan);
                dayDiv.appendChild(labelSpan);
            }

            dayDiv.addEventListener('click', () => {
                if (!dayDiv.classList.contains('disabled')) {
                    selectedDate = dateString;
                    const d = new Date(dateString);
                    
                    const formattedDate = `${String(d.getDate()).padStart(2, '0')} ${months[d.getMonth()].substring(0,3)}, ${d.getFullYear()}`;
                    const hiddenFormattedDate = `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
                    
                    dateInput.value = formattedDate;
                    hiddenDateInput.value = hiddenFormattedDate;
                    
                    calendarPopup.style.display = 'none';
                    renderCalendar(month, year);
                }
            });

            calendarGrid.appendChild(dayDiv);
        }
    }

    dateInput.addEventListener('click', () => {
        const isVisible = calendarPopup.style.display === 'block';
        calendarPopup.style.display = isVisible ? 'none' : 'block';
        if (!isVisible) renderCalendar(currentMonth, currentYear);
    });

    document.addEventListener('click', (e) => {
        if (!dateInput.contains(e.target) && !calendarPopup.contains(e.target)) {
            calendarPopup.style.display = 'none';
        }
    });

    prevMonthBtn.addEventListener('click', () => {
        currentMonth--;
        if (currentMonth < 0) { currentMonth = 11; currentYear--; }
        renderCalendar(currentMonth, currentYear);
    });

    nextMonthBtn.addEventListener('click', () => {
        currentMonth++;
        if (currentMonth > 11) { currentMonth = 0; currentYear++; }
        renderCalendar(currentMonth, currentYear);
    });

    // 5. Search Form Submission
    const searchForm = document.getElementById('trainSearchForm');
    const formFeedback = document.getElementById('formFeedback');

    if (searchForm) {
        searchForm.addEventListener('submit', (e) => {
            const from = document.getElementById('fromStation').value.trim();
            const to = document.getElementById('toStation').value.trim();
            const hiddenDate = hiddenDateInput.value;

            if (!from || !to || !hiddenDate) {
                e.preventDefault();
                formFeedback.textContent = "Please fill in all required fields.";
                return;
            }

            if (from === to) {
                e.preventDefault();
                formFeedback.textContent = "Source and destination stations cannot be the same.";
                return;
            }

            // Allow submission to backend
            const btn = searchForm.querySelector('button[type="submit"]');
            btn.innerHTML = '<i class="fa-solid fa-spinner fa-spin me-2"></i> Searching...';
            btn.disabled = true;
        });
    }
});