const express = require('express');
const cors = require('cors');
const fs = require('fs');
const path = require('path');

const app = express();
app.use(cors());
app.use(express.json({ limit: '10mb' }));

const SETTINGS_FILE = path.join(__dirname, 'ar-cards-object-settings-v1.json');

app.get('/settings', (req, res) => {
    try {
        if (!fs.existsSync(SETTINGS_FILE)) return res.json({ ok: true, data: {} });
        const raw = fs.readFileSync(SETTINGS_FILE, 'utf8');
        const data = JSON.parse(raw || '{}');
        return res.json({ ok: true, data });
    } catch (err) {
        console.error('GET /settings error', err);
        return res.status(500).json({ ok: false, error: err.message });
    }
});

app.post('/settings', (req, res) => {
    try {
        const data = req.body || {};
        fs.writeFileSync(SETTINGS_FILE, JSON.stringify(data, null, 2), 'utf8');
        return res.json({ ok: true });
    } catch (err) {
        console.error('POST /settings error', err);
        return res.status(500).json({ ok: false, error: err.message });
    }
});

const port = process.env.PORT || 3000;
app.listen(port, () => console.log(`Settings server listening on port ${port}`));
