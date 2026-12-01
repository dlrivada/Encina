```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.39GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   211.3 ns |     43.80 ns |    36.58 ns |   208.0 ns |  0.05 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   192.6 ns |     23.83 ns |    18.60 ns |   191.5 ns |  0.05 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,677.2 ns |    368.22 ns |   307.48 ns | 2,608.0 ns |  0.66 |    0.37 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,609.9 ns |    318.12 ns |   265.64 ns | 2,592.0 ns |  0.64 |    0.36 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 6,969.1 ns |  4,397.53 ns | 4,113.45 ns | 5,891.0 ns |  1.72 |    1.45 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   157.2 ns |     50.61 ns |    42.26 ns |   143.0 ns |  0.04 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 6,162.3 ns |  4,619.78 ns | 4,321.34 ns | 3,455.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   466.0 ns |  5,464.99 ns |   299.55 ns |   437.0 ns |  0.10 |    0.08 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   546.0 ns |  4,785.14 ns |   262.29 ns |   630.0 ns |  0.12 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,345.3 ns | 65,742.17 ns | 3,603.55 ns | 6,205.0 ns |  1.34 |    0.96 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,511.3 ns | 60,807.44 ns | 3,333.06 ns | 4,696.0 ns |  1.38 |    0.93 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,202.0 ns | 63,755.09 ns | 3,494.63 ns | 4,284.0 ns |  1.10 |    0.87 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   529.7 ns |  3,468.24 ns |   190.11 ns |   537.0 ns |  0.11 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,337.0 ns | 82,844.08 ns | 4,540.96 ns | 4,291.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
