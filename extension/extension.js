import Clutter from 'gi://Clutter';
import Gio from 'gi://Gio';
import GLib from 'gi://GLib';
import St from 'gi://St';

import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js';

export default class StayAwake extends Extension {
    enable() {
        this._panelItem = new PanelMenu.Button(0, 'Stay Awake', true);
        this._panelItem.can_focus = false;

        this._icon = new St.Icon({style_class: 'system-status-icon'});
        this._button = new St.Button({
            accessible_name: 'Stay Awake off',
            child: this._icon,
            can_focus: true,
            track_hover: true,
            x_expand: true,
            y_expand: true,
            x_align: Clutter.ActorAlign.CENTER,
        });
        this._panelItem.add_child(this._button);
        this._button.connect('clicked', () => this._toggle());
        this._showState(false);

        Main.panel.addToStatusArea(this.uuid, this._panelItem, 0, 'right');
    }

    disable() {
        const child = this._child;
        this._child = null;
        child?.force_exit();

        this._panelItem?.destroy();
        this._panelItem = null;
        this._button = null;
        this._icon = null;
    }

    _showState(active) {
        this._icon.icon_name = active ? 'weather-clear-symbolic' : 'weather-clear-night-symbolic';
        this._button.accessible_name = active ? 'Stay Awake on' : 'Stay Awake off';
    }

    _toggle() {
        if (this._child) {
            this._button.reactive = false;
            try {
                this._child.get_stdin_pipe().close(null);
            } catch (error) {
                console.error(error);
                this._child.force_exit();
            }
            return;
        }

        let child;
        try {
            const dotnet = GLib.find_program_in_path('dotnet');
            if (!dotnet)
                throw new Error('The .NET 10 runtime could not be found.');

            const helper = this.dir.get_child('backend').get_child('StayAwake.dll');
            child = Gio.Subprocess.new([dotnet, helper.get_path()],
                Gio.SubprocessFlags.STDIN_PIPE | Gio.SubprocessFlags.STDOUT_PIPE);
        } catch (error) {
            this._notifyError(error);
            return;
        }

        this._child = child;
        this._button.reactive = false;

        const output = new Gio.DataInputStream({base_stream: child.get_stdout_pipe()});
        output.read_line_async(GLib.PRIORITY_DEFAULT, null, (stream, result) => {
            try {
                const [line] = stream.read_line_finish_utf8(result);
                if (this._child === child && line === 'READY') {
                    this._showState(true);
                    this._button.reactive = true;
                }
            } catch (error) {
                console.error(error);
                if (this._child === child)
                    child.force_exit();
            }
        });

        child.wait_async(null, (process, result) => {
            const finished = process.wait_finish(result);
            if (this._child !== child)
                return;

            this._child = null;
            this._showState(false);
            this._button.reactive = true;
            if (!finished || !process.get_successful())
                this._notifyError(new Error('The suspend inhibitor stopped. See the session log for details.'));
        });
    }

    _notifyError(error) {
        console.error(error);
        Main.notifyError('Stay Awake', error.message);
    }
}
