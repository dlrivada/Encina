```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   368.4 ns |      43.64 ns |    36.44 ns |   371.0 ns |  0.12 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   441.7 ns |      38.89 ns |    32.47 ns |   441.0 ns |  0.14 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,494.9 ns |     145.21 ns |   121.25 ns | 3,507.0 ns |  1.10 |    0.10 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,353.1 ns |      95.69 ns |    79.90 ns | 3,356.0 ns |  1.06 |    0.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 3,093.3 ns |     128.15 ns |   107.01 ns | 3,095.0 ns |  0.98 |    0.09 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   463.1 ns |      25.87 ns |    22.93 ns |   461.0 ns |  0.15 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,188.1 ns |     326.28 ns |   289.24 ns | 3,111.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   540.7 ns |   2,113.47 ns |   115.85 ns |   551.0 ns |  0.11 |    0.05 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   544.7 ns |   2,374.51 ns |   130.16 ns |   552.0 ns |  0.11 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 7,183.0 ns | 107,048.85 ns | 5,867.71 ns | 4,157.0 ns |  1.48 |    1.30 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,734.0 ns |  61,183.39 ns | 3,353.67 ns | 4,218.0 ns |  1.18 |    0.83 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,503.7 ns |  63,861.02 ns | 3,500.44 ns | 3,978.0 ns |  1.13 |    0.83 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   568.0 ns |   1,482.91 ns |    81.28 ns |   581.0 ns |  0.12 |    0.05 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,958.0 ns |  61,548.96 ns | 3,373.71 ns | 4,919.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
