```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev       | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|-------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    57.58 ns |     11.13 ns |     8.691 ns |    60.00 ns |  0.08 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    64.62 ns |     15.16 ns |    12.659 ns |    60.00 ns |  0.09 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   808.08 ns |    155.29 ns |   129.677 ns |   792.00 ns |  1.11 |    0.27 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,563.64 ns |  1,261.22 ns | 1,118.041 ns |   991.50 ns |  2.16 |    1.56 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   754.92 ns |    199.34 ns |   166.454 ns |   741.00 ns |  1.04 |    0.29 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    61.69 ns |     19.39 ns |    16.188 ns |    60.00 ns |  0.09 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   747.92 ns |    163.51 ns |   136.540 ns |   761.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |              |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   364.00 ns |  3,922.49 ns |   215.005 ns |   381.00 ns |  0.18 |    0.19 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   430.67 ns |  4,261.40 ns |   233.582 ns |   501.00 ns |  0.22 |    0.21 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,982.33 ns | 52,018.15 ns | 2,851.290 ns | 4,877.00 ns |  2.02 |    2.23 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 3,588.33 ns | 48,198.41 ns | 2,641.918 ns | 3,445.00 ns |  1.82 |    2.04 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 3,491.67 ns | 44,799.81 ns | 2,455.629 ns | 3,715.00 ns |  1.77 |    1.94 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   280.33 ns |  4,190.12 ns |   229.674 ns |   230.00 ns |  0.14 |    0.17 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,478.67 ns | 51,198.92 ns | 2,806.386 ns | 2,955.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
