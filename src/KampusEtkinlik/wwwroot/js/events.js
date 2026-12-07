$(function () {
    const search = document.getElementById("event-search");
    const club = document.getElementById("event-club");
    const count = document.getElementById("event-count");
    const cards = document.querySelectorAll(".event-card");

    function filterEvents() {
        const query = search.value.trim().toLocaleLowerCase("tr-TR");
        let visible = 0;
        cards.forEach(card => {
            const matchesText = card.dataset.search.toLocaleLowerCase("tr-TR").includes(query);
            const matchesClub = !club.value || card.dataset.club === club.value;
            card.hidden = !(matchesText && matchesClub);
            if (!card.hidden) {
                visible++;
            }
        });
        count.textContent = visible === 0 ? "Eşleşen etkinlik yok" : visible + " etkinlik";
    }

    if (search && club) {
        $(search).on("input", filterEvents);
        $(club).on("change", filterEvents);
        filterEvents();
    }

    const form = $("#participation-form");
    const button = form.find("button");
    const message = $("#participation-message");
    let disabled = button.prop("disabled");

    function updateParticipation(data) {
        $("#remaining").text(data.remaining);
        $("#joined").text(data.joined ? "Katılım kaydın var" : "Katılım kaydın yok");
        form.find("[name=join]").val(String(!data.joined));
        disabled = data.closed || (!data.joined && data.remaining === 0);
        button.text(data.closed ? "Katılım kapalı" :
            data.joined ? "Katılımı iptal et" : disabled ? "Kontenjan dolu" : "Etkinliğe katıl");
    }

    form.on("submit", function (event) {
        event.preventDefault();
        if (button.prop("disabled")) {
            return;
        }
        button.prop("disabled", true);
        message.text("");

        $.ajax({
            url: form.attr("action"),
            method: "POST",
            data: form.serialize(),
            dataType: "json"
        }).done(data => {
            updateParticipation(data);
            message.removeClass("text-danger").addClass("text-success").text(data.message);
        }).fail(xhr => {
            const data = xhr.responseJSON;
            if (xhr.status === 409 && data) {
                updateParticipation(data);
            }
            if (xhr.status === 404) {
                disabled = true;
            }
            message.removeClass("text-success").addClass("text-danger")
                .text(data?.message ?? "İşlem tamamlanamadı. Sayfayı yenileyip tekrar dene.");
        }).always(() => {
            button.prop("disabled", disabled);
        });
    });
});
