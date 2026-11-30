```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   407.5 ns |     28.08 ns |    24.90 ns |   411.0 ns |  0.17 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   327.1 ns |     45.22 ns |    40.09 ns |   340.0 ns |  0.14 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,315.0 ns |    185.88 ns |   155.22 ns | 2,344.0 ns |  0.97 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,698.5 ns |    274.16 ns |   228.94 ns | 2,784.0 ns |  1.13 |    0.20 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,495.8 ns |    228.32 ns |   202.40 ns | 2,498.5 ns |  1.05 |    0.18 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   382.1 ns |     49.61 ns |    43.98 ns |   370.5 ns |  0.16 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,442.0 ns |    478.80 ns |   424.44 ns | 2,363.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   466.7 ns |  2,050.56 ns |   112.40 ns |   440.0 ns |  0.14 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   454.0 ns |  1,558.42 ns |    85.42 ns |   421.0 ns |  0.13 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,960.3 ns | 69,018.68 ns | 3,783.15 ns | 3,345.0 ns |  1.46 |    1.28 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,598.3 ns | 80,797.27 ns | 4,428.77 ns | 3,785.0 ns |  1.65 |    1.48 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,319.7 ns | 66,810.03 ns | 3,662.08 ns | 2,524.0 ns |  1.28 |    1.20 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   380.7 ns |    942.75 ns |    51.68 ns |   410.0 ns |  0.11 |    0.06 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,589.7 ns | 60,911.45 ns | 3,338.76 ns | 3,114.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
