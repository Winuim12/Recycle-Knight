(() => {
    "use strict";
    const data = window.auditData;
    const get = id => document.getElementById(id);
    const labels = {
        idle: "Đứng", walk: "Đi bộ", punch: "Đấm", swing: "Vung vũ khí",
        fire: "Bắn", hurt: "Bị thương", pickup: "Nhặt rác",
        "clean-tree": "Dọn gốc cây", fertilize: "Bón phân", defeat: "Gục"
    };
    const models = ["male", "female"];
    let motion = false;
    const node = (tag, text) => {
        const element = document.createElement(tag);
        if (text !== undefined) element.textContent = text;
        return element;
    };
    const link = (name, path) => {
        const anchor = node("a", name);
        anchor.href = path;
        return anchor;
    };
    const picture = (file, alt) => {
        const img = node("img");
        img.src = file;
        img.alt = alt;
        img.loading = "lazy";
        return img;
    };
    const options = (select, values) => {
        select.replaceChildren(...values.map(([value, title]) => {
            const option = node("option", title);
            option.value = value;
            return option;
        }));
    };
    get("counts").textContent = new Intl.NumberFormat("vi-VN").format(data.frames) +
        " khung Unity · 12 tổ hợp · 4 hướng · " + data.sprites + " sprite xuất từ nguồn";
    options(get("combo"), Object.entries(data.combos));
    function layers(rows) {
        const host = get("layers");
        host.replaceChildren();
        for (const [i, frame] of rows.entries()) {
            host.append(node("h3", i === 0 ? "Nam" : "Nữ"));
            host.append(node("p", "Bộ rig " + frame.runtimeAnimation + " · góc thân " +
                frame.bodyRotation.toFixed(1) + "° · sorting group " + frame.sortGroup +
                (frame.displayedWeapon ? " · " + frame.displayedWeapon : "")));
            const table = node("table");
            const head = table.createTHead().insertRow();
            for (const text of ["Lớp", "Sprite", "X/Y cục bộ", "X/Y so với gốc", "Góc Z", "Scale", "Lật X", "Lớp / thứ tự"]) {
                head.append(node("th", text));
            }
            const body = table.createTBody();
            const vector = v => v.slice(0, 2).map(n => n.toFixed(3)).join(" / ");
            for (const item of frame.layers) {
                const line = body.insertRow();
                for (const text of [item.layer, item.sprite.name, vector(item.position), vector(item.worldOffset),
                    item.rotation.toFixed(1) + "°", vector(item.scale), item.flipX ? "Có" : "Không",
                    item.sortingLayer + " / " + item.sortingOrder]) line.insertCell().textContent = text;
            }
            host.append(table);
        }
    }
    function update(reset = false) {
        const sequence = data.views[get("combo").value][get("state").value][get("face").value];
        const frames = sequence.male.frames;
        const frameSlider = get("frame");
        frameSlider.max = frames.length - 1;
        if (reset) frameSlider.value = 0;
        const index = Number(frameSlider.value);
        for (const model of models) {
            const version = sequence[model];
            const file = version.frames[index].file;
            get(model).src = motion ? version.gif : file;
            get(model + "-link").href = file;
            get(model + "-gif").href = version.gif;
            get(model + "-sheet").href = version.sheet;
        }
        get("frame-label").textContent = "Khung " + String(index).padStart(2, "0") + " / " + frames[index].timeMs + " ms";
        get("play").textContent = motion ? "Dừng GIF" : "Chạy GIF";
        get("pair-sheet").href = sequence.sheet;
        get("sheet").src = sequence.sheet;
        const strip = get("timeline");
        if (strip.dataset.sequence !== sequence.sheet) {
            strip.dataset.sequence = sequence.sheet;
            strip.replaceChildren(...frames.map((f, i) => {
                const button = node("button");
                button.type = "button";
                button.append(picture(f.file, ""), node("span", String(i).padStart(2, "0") + " · " + f.timeMs + " ms"));
                button.addEventListener("click", () => {
                    motion = false; frameSlider.value = i; update();
                });
                return button;
            }));
        }
        [...strip.children].forEach((button, i) => button.setAttribute("aria-current", i === index));
        layers(models.map(model => sequence[model].frames[index]));
    }
    function configureState() {
        const states = data.views[get("combo").value];
        options(get("state"), Object.keys(labels).filter(key => states[key]).map(key => [key, labels[key]]));
    }
    get("combo").addEventListener("change", () => { motion = false; configureState(); update(true); });
    for (const control of ["state", "face"]) {
        get(control).addEventListener("change", () => { motion = false; update(true); });
    }
    get("frame").addEventListener("input", () => { motion = false; update(); });
    get("play").addEventListener("click", () => { motion = !motion; update(); });
    document.querySelectorAll("[data-view]").forEach(anchor => {
        anchor.addEventListener("click", () => {
            const [combo, state, face, frame] = anchor.dataset.view.split(",");
            motion = false;
            get("combo").value = combo;
            configureState();
            get("state").value = state;
            get("face").value = face;
            update(true);
            get("frame").value = frame;
            update();
        });
    });
    function tierSheets() {
        const face = get("tier-face").value;
        const host = get("tier-sheets");
        host.replaceChildren();
        for (const [folder, title] of [["weapons","Vũ khí"],["armor","Áo giáp"],["combinations","Tổ hợp"]]) {
            const details = node("details");
            const path = "contact_sheets/" + folder + "/" + face + ".png";
            const anchor = link("", path);
            anchor.className = "sheet";
            anchor.append(picture(path, title + " · " + face));
            details.append(node("summary", title), anchor);
            if (folder !== "combinations") details.append(link("Contact sheet biểu tượng", "contact_sheets/" + folder + "/icons.png"));
            host.append(details);
        }
        host.firstElementChild.open = true;
    }
    function rows(entries) {
        const table = node("table");
        const header = table.createTHead().insertRow();
        ["Loại", "Hướng / khung", "Kích thước", "PPU", "Pivot (px)", "Tệp"].forEach(text => header.append(node("th", text)));
        const body = table.createTBody();
        for (const asset of entries) {
            const row = body.insertRow();
            for (const text of [asset.variant, asset.direction + " / " + asset.index,
                asset.rect[2] + " × " + asset.rect[3], asset.ppu.toFixed(2), asset.pivot.map(n => n.toFixed(1)).join(" / ")]) {
                row.insertCell().textContent = text;
            }
            row.insertCell().append(link("PNG", asset.file), " · ", link("Phóng to", asset.enlarged), " · ", link("Sheet", asset.sheet));
        }
        const wrap = node("div");
        wrap.className = "frame-table";
        wrap.append(table);
        return wrap;
    }
    for (const [, id, name, tier, stats] of data.items) {
        const card = node("article");
        card.className = "asset-card";
        const list = data.assets[id];
        const icon = list.find(asset => asset.variant === "inventory-icon");
        const imageLink = link("", icon.enlarged);
        imageLink.append(picture(icon.enlarged, name));
        const table = node("details");
        table.append(node("summary", "Khung gốc, pivot và PPU"));
        table.addEventListener("toggle", () => {
            if (table.open && table.childElementCount === 1) table.append(rows(list));
        });
        card.append(node("h3", tier + " · " + name), node("small", id + " · " + stats),
            imageLink, link("Sheet thiết kế gốc", data.originals[id]), table);
        get("item-list").append(card);
    }
    get("shared").addEventListener("toggle", () => {
        const host = get("shared-assets");
        if (host.childElementCount) return;
        for (const [key, entries] of Object.entries(data.assets)) {
            if (data.items.some(([, id]) => id === key)) continue;
            const table = node("details");
            table.append(node("summary", key));
            table.addEventListener("toggle", () => {
                if (table.open && table.childElementCount === 1) table.append(rows(entries));
            });
            host.append(table);
        }
    });
    get("tier-face").addEventListener("change", tierSheets);
    configureState();
    update(true);
    tierSheets();
})();
