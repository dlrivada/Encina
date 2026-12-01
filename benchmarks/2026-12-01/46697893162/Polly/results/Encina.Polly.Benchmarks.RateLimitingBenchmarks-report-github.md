```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   437.7 ns |     59.62 ns |    49.78 ns |   441.0 ns |  0.14 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   447.8 ns |     69.90 ns |    58.37 ns |   411.0 ns |  0.15 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,310.5 ns |     86.27 ns |    67.35 ns | 3,346.5 ns |  1.09 |    0.02 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,394.9 ns |    107.85 ns |    90.06 ns | 3,417.0 ns |  1.11 |    0.03 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,914.0 ns |    128.99 ns |   107.72 ns | 2,905.0 ns |  0.96 |    0.04 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   412.7 ns |     38.94 ns |    32.52 ns |   420.0 ns |  0.14 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,050.4 ns |     46.47 ns |    38.81 ns | 3,036.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   614.7 ns |  1,186.59 ns |    65.04 ns |   612.0 ns |  0.14 |    0.06 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   574.3 ns |  2,792.74 ns |   153.08 ns |   631.0 ns |  0.13 |    0.06 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,762.7 ns | 69,628.17 ns | 3,816.56 ns | 5,149.0 ns |  1.52 |    1.03 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,131.3 ns | 65,645.86 ns | 3,598.27 ns | 4,479.0 ns |  1.37 |    0.96 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,467.0 ns | 67,174.12 ns | 3,682.04 ns | 3,607.0 ns |  1.23 |    0.93 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   567.7 ns |    690.70 ns |    37.86 ns |   551.0 ns |  0.13 |    0.05 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,687.0 ns | 68,669.41 ns | 3,764.00 ns | 3,837.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
