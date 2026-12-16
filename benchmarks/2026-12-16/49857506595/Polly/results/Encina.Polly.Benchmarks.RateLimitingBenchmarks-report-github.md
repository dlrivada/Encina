```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    65.77 ns |     28.91 ns |    24.14 ns |    60.00 ns |  0.08 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    56.75 ns |     20.85 ns |    16.28 ns |    50.00 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,038.38 ns |    507.34 ns |   423.65 ns |   921.00 ns |  1.30 |    0.53 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |   725.69 ns |    232.86 ns |   194.45 ns |   661.00 ns |  0.91 |    0.26 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   822.69 ns |    155.65 ns |   129.98 ns |   811.00 ns |  1.03 |    0.19 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    73.23 ns |     30.89 ns |    25.80 ns |    70.00 ns |  0.09 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   810.33 ns |    114.60 ns |    89.47 ns |   811.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   280.33 ns |  5,319.86 ns |   291.60 ns |   170.00 ns |  0.15 |    0.21 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   514.00 ns |  7,791.33 ns |   427.07 ns |   380.00 ns |  0.28 |    0.33 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,912.67 ns | 44,714.87 ns | 2,450.97 ns | 4,126.00 ns |  2.11 |    2.22 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 3,765.33 ns | 45,170.72 ns | 2,475.96 ns | 4,046.00 ns |  2.03 |    2.18 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 3,184.67 ns | 46,853.37 ns | 2,568.19 ns | 2,934.00 ns |  1.72 |    2.04 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   410.67 ns |  6,584.20 ns |   360.90 ns |   391.00 ns |  0.22 |    0.28 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,171.67 ns | 42,925.93 ns | 2,352.92 ns | 3,015.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
