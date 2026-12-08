```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   368.7 ns |     145.20 ns |   135.82 ns |   310.0 ns |  0.17 |    0.06 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   246.3 ns |      32.09 ns |    25.05 ns |   251.0 ns |  0.12 |    0.01 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,377.2 ns |     195.24 ns |   163.04 ns | 2,374.0 ns |  1.12 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,388.2 ns |     197.95 ns |   165.30 ns | 2,363.0 ns |  1.12 |    0.11 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,164.7 ns |     337.16 ns |   298.88 ns | 2,148.5 ns |  1.02 |    0.15 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   288.9 ns |      99.56 ns |    88.26 ns |   260.0 ns |  0.14 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,133.9 ns |     189.73 ns |   158.43 ns | 2,163.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   387.0 ns |   2,138.25 ns |   117.20 ns |   410.0 ns |  0.10 |    0.06 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   423.7 ns |   2,743.87 ns |   150.40 ns |   510.0 ns |  0.11 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,029.0 ns |  67,272.01 ns | 3,687.41 ns | 4,988.0 ns |  1.50 |    1.27 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,411.0 ns |  67,654.06 ns | 3,708.35 ns | 4,156.0 ns |  1.34 |    1.21 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,837.0 ns |  59,065.56 ns | 3,237.58 ns | 3,816.0 ns |  1.20 |    1.07 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   490.7 ns |   1,898.60 ns |   104.07 ns |   541.0 ns |  0.12 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,486.0 ns | 105,556.07 ns | 5,785.88 ns | 3,935.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
