```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   370.7 ns |     47.50 ns |    39.67 ns |   361.0 ns |  0.18 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   332.3 ns |     47.32 ns |    41.95 ns |   331.0 ns |  0.16 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,179.3 ns |    250.48 ns |   209.17 ns | 2,193.0 ns |  1.05 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,305.5 ns |    212.09 ns |   177.10 ns | 2,333.0 ns |  1.11 |    0.15 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,094.8 ns |    268.67 ns |   224.35 ns | 2,154.0 ns |  1.01 |    0.16 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   261.2 ns |     41.75 ns |    32.60 ns |   265.5 ns |  0.13 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,106.3 ns |    287.71 ns |   240.25 ns | 2,103.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   404.0 ns |  1,296.07 ns |    71.04 ns |   390.0 ns |  0.13 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   314.0 ns |  2,460.33 ns |   134.86 ns |   371.0 ns |  0.10 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,800.3 ns | 63,765.87 ns | 3,495.22 ns | 3,375.0 ns |  1.59 |    1.40 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,710.7 ns | 58,305.00 ns | 3,195.89 ns | 3,646.0 ns |  1.56 |    1.32 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,212.7 ns | 62,888.52 ns | 3,447.13 ns | 2,303.0 ns |  1.39 |    1.33 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   390.3 ns |  1,748.96 ns |    95.87 ns |   400.0 ns |  0.13 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,269.7 ns | 58,500.36 ns | 3,206.60 ns | 3,025.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
