/* eslint-disable */

import { ConnectionStatus } from "../models/connection-status";
import { WeatherForecast } from "../models/weather-forecast";
import { Injectable } from "@angular/core";
import { HubConnection } from "@microsoft/signalr";
import { HubConnectionBuilder } from "@microsoft/signalr";
import { IHttpConnectionOptions } from "@microsoft/signalr";
import { LogLevel } from "@microsoft/signalr";
import { Observable } from "rxjs";
import { filter } from "rxjs/operators";
import { map } from "rxjs/operators";
import { mergeMap } from "rxjs/operators";
import { take } from "rxjs/operators";
import { ReplaySubject } from "rxjs";
import { Subject } from "rxjs";

@Injectable({
    providedIn: "root"
})
export class WeatherForecastHubService {
    private isClosed: boolean = true;
    public serviceUrl: string = "";
    public options: IHttpConnectionOptions = {
    };
    public logLevel: LogLevel = LogLevel.Error;
    private connection?: ReplaySubject<HubConnection>;
    private readonly timeouts: number[] = [0, 0, 1000, 2000, 5000];
    private readonly connectErrorSubject: Subject<Error> = new Subject<Error>();
    public readonly connectError$: Observable<Error> = this.connectErrorSubject.asObservable();
    private readonly statusSubject: ReplaySubject<ConnectionStatus> = new ReplaySubject<ConnectionStatus>(1);
    public readonly status$: Observable<ConnectionStatus> = this.statusSubject.asObservable();
    private readonly updatedSubject: Subject<WeatherForecast[]> = new Subject<WeatherForecast[]>();
    public readonly updated$: Observable<WeatherForecast[]> = this.updatedSubject.asObservable();
    private readonly dayChangedSubject: Subject<Temporal.PlainDate> = new Subject<Temporal.PlainDate>();
    public readonly dayChanged$: Observable<Temporal.PlainDate> = this.dayChangedSubject.asObservable();

    // Connects to the hub via given serviceUrl.
    // Automatically reconnects on connection loss.
    // If timeout is configured, goes to sleeping state and reconnects after the timeout
    public connect(trial: number = 0): Observable<void> {
        if (! this.serviceUrl) {
            throw new Error("serviceUrl can not be empty. Set it via service.serviceUrl.")
        }
        if (this.connection && ! this.isClosed) {
            return this.status$.pipe(filter(status => status === ConnectionStatus.connected), take(1), map(() => {
            }));
        }
        this.isClosed = false;
        this.connection = this.connection ? this.connection : new ReplaySubject<HubConnection>(1);
        let hubConnection: HubConnection = new HubConnectionBuilder().withUrl(this.serviceUrl, this.options).configureLogging(this.logLevel).build();
        let startConnection: () => Observable<void> = () => {
            this.statusSubject.next(ConnectionStatus.connecting);
            let subject = new Subject<void>();
            hubConnection.start().then(() => {
                subject.next();
                subject.complete();
                this.statusSubject.next(ConnectionStatus.connected);
            }).catch(error => {
                if (this.isClosed) {
                    return;
                }
                this.connectErrorSubject.next(error);
                this.statusSubject.next(ConnectionStatus.sleeping);
                const timeout: number = this.timeouts[trial] ??  this.timeouts[this.timeouts.length - 1] ??  5000;
                trial++;
                setTimeout(() => {
                    if (this.isClosed) {
                        return;
                    }
                    startConnection().subscribe(() => {
                        subject.next();
                        subject.complete();
                    }, innerError => subject.error(innerError))
                }, timeout);
            });
            return subject;
        };
        hubConnection.on("Updated", (forecast: WeatherForecast[]) => {
            forecast?.forEach(m => this.convertWeatherForecastDate(m));
            this.updatedSubject.next(forecast);
        });
        hubConnection.on("DayChanged", (day: Temporal.PlainDate) => {
            day = this.convertPlainDate(day);
            this.dayChangedSubject.next(day);
        });
        hubConnection.onclose(() => {
            if (! this.isClosed) {
                startConnection();
            }
        });
        this.connection.next(hubConnection);
        return startConnection();
    }

    // Close an active connection to the hub.
    // If the service is reconnecting/sleeping the connection attempt will be canceled
    public disconnect(): void {
        this.isClosed = true;
        this.connection?.pipe(take(1)).subscribe(hubConnection => {
            hubConnection.stop().then(() => {
                this.statusSubject.next(ConnectionStatus.disconnected);
            });
        });
    }

    // Send a "Fetch" message to the hub with the given parameters. Automatically connects to the hub.
    public fetch(): Observable<void> {
        let subject = new Subject<void>();
        this.connect().pipe(mergeMap(() => this.connection!), take(1), mergeMap(connection => connection.send("Fetch"))).subscribe(() => {
            subject.next();
            subject.complete();
        }, error => subject.error(error));
        return subject;
    }

    private convertDate(value: string | Date): Date
    private convertDate(value: string | Date | undefined): Date | undefined
    private convertDate(value: string | Date | undefined): Date | undefined {
        return value === "0001-01-01T00:00:00" ? new Date("0001-01-01T00:00:00Z") : typeof(value) === "string" ? new Date(value) : value;
    }

    private convertPlainDate(value: string | Temporal.PlainDate): Temporal.PlainDate
    private convertPlainDate(value: string | Temporal.PlainDate | undefined): Temporal.PlainDate | undefined
    private convertPlainDate(value: string | Temporal.PlainDate | undefined): Temporal.PlainDate | undefined {
        return typeof(value) === "string" ? Temporal.PlainDate.from(value) : value;
    }

    public convertWeatherForecastDate(model?: WeatherForecast): void {
        if (!model) {
            return;
        }
        model.date = this.convertDate(model.date) ?? model.date;
    }
}

// outputid:627408ca-a818-4326-b843-415f5bbfb028
