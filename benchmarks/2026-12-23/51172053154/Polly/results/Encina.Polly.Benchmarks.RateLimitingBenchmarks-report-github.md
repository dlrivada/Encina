```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev       | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|--------------:|-------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    535.2 ns |      50.80 ns |     39.66 ns |   541.0 ns |  0.17 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    471.0 ns |      47.77 ns |     37.30 ns |   476.0 ns |  0.15 |    0.01 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |  3,933.0 ns |     606.92 ns |    506.80 ns | 3,727.0 ns |  1.24 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |  3,710.6 ns |     298.67 ns |    249.41 ns | 3,666.0 ns |  1.17 |    0.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |  3,241.2 ns |     147.06 ns |    114.82 ns | 3,226.5 ns |  1.02 |    0.05 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    495.9 ns |     100.24 ns |     88.86 ns |   501.0 ns |  0.16 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |  3,185.8 ns |     147.12 ns |    114.86 ns | 3,191.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |               |              |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |    611.7 ns |   3,023.20 ns |    165.71 ns |   602.0 ns |  0.12 |    0.06 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |    891.3 ns |   5,775.81 ns |    316.59 ns |   861.0 ns |  0.17 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 15,833.0 ns | 366,851.95 ns | 20,108.39 ns | 5,050.0 ns |  3.08 |    3.92 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           |  6,669.0 ns |  79,940.94 ns |  4,381.83 ns | 4,368.0 ns |  1.30 |    0.99 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           |  6,785.7 ns |  62,027.86 ns |  3,399.96 ns | 5,269.0 ns |  1.32 |    0.85 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |    627.7 ns |   2,106.60 ns |    115.47 ns |   561.0 ns |  0.12 |    0.06 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           |  6,742.3 ns |  86,874.42 ns |  4,761.88 ns | 4,268.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
