```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   338.2 ns |     67.21 ns |    56.13 ns |   360.0 ns |  0.16 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   243.8 ns |     31.65 ns |    24.71 ns |   240.5 ns |  0.12 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,360.5 ns |    254.06 ns |   212.15 ns | 2,414.0 ns |  1.14 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,317.8 ns |    188.27 ns |   166.90 ns | 2,258.5 ns |  1.12 |    0.15 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,194.1 ns |    328.78 ns |   274.55 ns | 2,213.0 ns |  1.06 |    0.17 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   216.5 ns |     85.38 ns |    71.30 ns |   200.0 ns |  0.10 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,107.0 ns |    335.39 ns |   280.06 ns | 2,023.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   354.0 ns |  1,496.32 ns |    82.02 ns |   391.0 ns |  0.10 |    0.05 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   504.3 ns |  3,051.36 ns |   167.26 ns |   450.0 ns |  0.14 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,238.3 ns | 60,845.03 ns | 3,335.12 ns | 4,607.0 ns |  1.44 |    1.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,011.0 ns | 60,773.10 ns | 3,331.18 ns | 4,167.0 ns |  1.38 |    1.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,460.3 ns | 57,800.02 ns | 3,168.21 ns | 3,215.0 ns |  1.23 |    1.01 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   430.7 ns |  4,443.44 ns |   243.56 ns |   390.0 ns |  0.12 |    0.09 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,754.0 ns | 58,522.45 ns | 3,207.81 ns | 3,486.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
