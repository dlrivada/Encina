```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    505.9 ns |      57.78 ns |    51.22 ns |   500.5 ns |  0.17 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    514.5 ns |      77.16 ns |    68.40 ns |   516.0 ns |  0.17 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |  3,434.9 ns |     157.58 ns |   131.59 ns | 3,476.0 ns |  1.15 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |  3,641.8 ns |     163.00 ns |   127.26 ns | 3,636.5 ns |  1.22 |    0.11 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |  3,156.5 ns |      88.88 ns |    74.22 ns | 3,155.0 ns |  1.06 |    0.09 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    508.5 ns |      69.42 ns |    57.96 ns |   491.0 ns |  0.17 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |  3,013.5 ns |     318.08 ns |   281.97 ns | 2,911.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |    571.0 ns |   2,936.05 ns |   160.93 ns |   591.0 ns |  0.09 |    0.08 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |    581.0 ns |   1,315.57 ns |    72.11 ns |   561.0 ns |  0.09 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           |  8,208.7 ns |  83,536.99 ns | 4,578.94 ns | 8,135.0 ns |  1.34 |    1.31 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           |  6,104.7 ns |  70,106.14 ns | 3,842.75 ns | 4,498.0 ns |  0.99 |    1.02 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           |  5,437.0 ns |  62,874.66 ns | 3,446.37 ns | 3,677.0 ns |  0.89 |    0.91 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |    621.7 ns |   1,975.92 ns |   108.31 ns |   591.0 ns |  0.10 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 10,102.7 ns | 132,168.77 ns | 7,244.62 ns | 9,759.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
