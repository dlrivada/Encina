```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.72GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   253.8 ns |     44.36 ns |    37.04 ns |   236.0 ns |  0.08 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   369.5 ns |     76.18 ns |    63.61 ns |   360.0 ns |  0.12 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 6,231.7 ns |  3,387.55 ns | 3,168.72 ns | 5,072.0 ns |  1.95 |    0.98 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,874.8 ns |    380.90 ns |   318.07 ns | 2,842.0 ns |  0.90 |    0.13 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 3,417.6 ns |  1,057.99 ns |   883.47 ns | 3,155.0 ns |  1.07 |    0.29 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   254.3 ns |     42.87 ns |    35.80 ns |   253.0 ns |  0.08 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,220.9 ns |    384.29 ns |   320.90 ns | 3,143.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   556.3 ns |  5,782.15 ns |   316.94 ns |   440.0 ns |  0.12 |    0.09 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   604.7 ns |  5,872.39 ns |   321.89 ns |   531.0 ns |  0.13 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,014.7 ns | 65,308.60 ns | 3,579.78 ns | 5,217.0 ns |  1.30 |    1.03 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,549.7 ns | 78,266.30 ns | 4,290.04 ns | 5,717.0 ns |  1.41 |    1.19 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 7,184.0 ns | 73,330.05 ns | 4,019.47 ns | 5,239.0 ns |  1.55 |    1.20 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   591.0 ns |  3,772.92 ns |   206.81 ns |   578.0 ns |  0.13 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,730.0 ns | 96,120.16 ns | 5,268.67 ns | 4,618.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
