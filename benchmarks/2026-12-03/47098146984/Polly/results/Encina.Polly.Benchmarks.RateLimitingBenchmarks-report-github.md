```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   276.5 ns |     28.19 ns |    23.54 ns |   290.0 ns |  0.14 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   323.8 ns |     60.39 ns |    56.49 ns |   330.0 ns |  0.16 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,311.9 ns |    321.29 ns |   268.29 ns | 2,313.0 ns |  1.17 |    0.19 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,216.9 ns |    128.87 ns |   114.24 ns | 2,213.0 ns |  1.12 |    0.15 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,085.2 ns |    218.47 ns |   193.67 ns | 2,003.0 ns |  1.05 |    0.16 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   294.2 ns |     67.10 ns |    56.03 ns |   290.0 ns |  0.15 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,008.1 ns |    264.12 ns |   234.14 ns | 2,073.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   410.3 ns |  1,734.63 ns |    95.08 ns |   360.0 ns |  0.12 |    0.06 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   393.7 ns |    727.54 ns |    39.88 ns |   400.0 ns |  0.11 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,623.3 ns | 57,256.38 ns | 3,138.42 ns | 3,385.0 ns |  1.35 |    1.06 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,670.0 ns | 61,767.76 ns | 3,385.70 ns | 3,265.0 ns |  1.36 |    1.12 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,386.3 ns | 63,513.80 ns | 3,481.41 ns | 2,914.0 ns |  1.28 |    1.13 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   423.7 ns |  4,910.25 ns |   269.15 ns |   310.0 ns |  0.12 |    0.09 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,470.0 ns | 55,534.98 ns | 3,044.06 ns | 3,145.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
