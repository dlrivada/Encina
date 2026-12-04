```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.54 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   712.1 ns |    299.53 ns |   265.52 ns |   723.50 ns |  0.77 |    0.33 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   676.6 ns |    278.12 ns |   246.55 ns |   713.00 ns |  0.73 |    0.31 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,592.1 ns |    864.73 ns |   722.08 ns | 2,766.00 ns |  2.79 |    1.00 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,206.8 ns |    432.97 ns |   361.55 ns |   982.00 ns |  1.30 |    0.49 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,793.7 ns |    680.60 ns |   568.33 ns | 2,917.00 ns |  3.00 |    0.92 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   118.8 ns |     54.54 ns |    45.55 ns |    88.00 ns |  0.13 |    0.06 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   997.5 ns |    378.30 ns |   315.90 ns |   880.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   607.7 ns |  1,154.17 ns |    63.26 ns |   601.00 ns |  0.30 |    0.26 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   666.7 ns |  3,658.64 ns |   200.54 ns |   638.00 ns |  0.33 |    0.30 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,274.3 ns | 59,328.17 ns | 3,251.98 ns | 5,210.00 ns |  2.62 |    2.84 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,759.3 ns | 27,829.73 ns | 1,525.44 ns | 4,544.00 ns |  2.37 |    2.16 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,130.0 ns | 38,156.70 ns | 2,091.50 ns | 4,709.00 ns |  2.05 |    2.07 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   768.0 ns |  3,762.06 ns |   206.21 ns |   710.00 ns |  0.38 |    0.34 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,544.3 ns | 46,584.11 ns | 2,553.43 ns | 3,624.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
