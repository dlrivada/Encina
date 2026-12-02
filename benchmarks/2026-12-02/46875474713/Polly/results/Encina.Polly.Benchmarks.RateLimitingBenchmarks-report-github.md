```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev       | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|--------------:|-------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    376.5 ns |      31.28 ns |     24.42 ns |   371.0 ns |  0.16 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    288.9 ns |      38.36 ns |     32.03 ns |   291.0 ns |  0.12 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |  2,410.5 ns |     136.72 ns |    114.16 ns | 2,403.0 ns |  1.04 |    0.13 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |  2,412.8 ns |     169.52 ns |    141.56 ns | 2,403.0 ns |  1.04 |    0.14 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |  2,109.6 ns |     287.15 ns |    254.55 ns | 1,978.0 ns |  0.91 |    0.15 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    263.4 ns |      28.20 ns |     23.55 ns |   270.0 ns |  0.11 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |  2,347.7 ns |     364.58 ns |    323.19 ns | 2,193.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |               |              |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |    387.0 ns |   2,037.83 ns |    111.70 ns |   431.0 ns |  0.11 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |    557.7 ns |   2,429.45 ns |    133.17 ns |   591.0 ns |  0.16 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           |  5,564.7 ns |  63,879.12 ns |  3,501.43 ns | 4,507.0 ns |  1.64 |    1.39 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 11,112.7 ns | 262,119.15 ns | 14,367.64 ns | 3,585.0 ns |  3.27 |    4.58 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           |  5,808.7 ns | 105,917.11 ns |  5,805.67 ns | 2,954.0 ns |  1.71 |    1.95 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |    440.7 ns |   1,286.19 ns |     70.50 ns |   441.0 ns |  0.13 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           |  4,877.3 ns |  65,955.32 ns |  3,615.23 ns | 3,706.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
