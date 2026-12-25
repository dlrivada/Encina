```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   285.1 ns |     33.82 ns |    28.24 ns |   281.0 ns |  0.13 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   283.7 ns |     32.15 ns |    26.85 ns |   291.0 ns |  0.13 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,110.2 ns |    247.64 ns |   206.79 ns | 2,163.0 ns |  0.99 |    0.12 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,244.2 ns |    267.78 ns |   223.61 ns | 2,264.0 ns |  1.05 |    0.13 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,081.4 ns |    236.46 ns |   184.61 ns | 2,028.0 ns |  0.97 |    0.11 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   240.9 ns |     54.72 ns |    48.51 ns |   225.0 ns |  0.11 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,151.5 ns |    202.70 ns |   158.26 ns | 2,153.5 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   467.3 ns |  3,949.26 ns |   216.47 ns |   491.0 ns |  0.15 |    0.10 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   384.3 ns |  3,213.87 ns |   176.16 ns |   481.0 ns |  0.12 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,543.3 ns | 61,215.54 ns | 3,355.43 ns | 3,255.0 ns |  1.41 |    1.24 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,937.0 ns | 59,342.66 ns | 3,252.77 ns | 3,976.0 ns |  1.53 |    1.25 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,379.7 ns | 66,685.60 ns | 3,655.26 ns | 2,504.0 ns |  1.36 |    1.30 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   354.0 ns |  2,844.32 ns |   155.91 ns |   401.0 ns |  0.11 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,479.7 ns | 60,864.25 ns | 3,336.18 ns | 3,114.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
