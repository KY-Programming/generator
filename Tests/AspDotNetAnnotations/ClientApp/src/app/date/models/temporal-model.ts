/* eslint-disable */

import { DateModel } from "./date-model";

export class TemporalModel {
    public day: Temporal.PlainDate = new Temporal.PlainDate(1, 1, 1);
    public time: Temporal.PlainTime = new Temporal.PlainTime();
    public optionalDay?: Temporal.PlainDate;
    public days: Temporal.PlainDate[] = [];
    public moment: Date = new Date(0);
    public model: DateModel | undefined;
    public dayAsString: string = "";

    public constructor(init?: Partial<TemporalModel>) {
        Object.assign(this, init);
    }
}

// outputid:627408ca-a818-4326-b843-415f5bbfb028
