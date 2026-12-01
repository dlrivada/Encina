```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   262.4 ns |     48.62 ns |    43.10 ns |   260.5 ns |  0.12 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   342.9 ns |     39.59 ns |    33.06 ns |   341.0 ns |  0.16 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,216.5 ns |    105.38 ns |    82.27 ns | 2,223.5 ns |  1.01 |    0.09 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,359.7 ns |    229.27 ns |   191.45 ns | 2,333.0 ns |  1.08 |    0.12 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,025.4 ns |    242.82 ns |   189.58 ns | 2,083.0 ns |  0.93 |    0.11 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   260.1 ns |     68.63 ns |    60.84 ns |   240.0 ns |  0.12 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,202.6 ns |    218.32 ns |   182.31 ns | 2,204.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   367.0 ns |  2,884.41 ns |   158.10 ns |   331.0 ns |  0.13 |    0.09 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   424.3 ns |    379.77 ns |    20.82 ns |   431.0 ns |  0.15 |    0.08 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,650.3 ns | 57,421.68 ns | 3,147.48 ns | 3,496.0 ns |  1.67 |    1.38 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,811.0 ns | 62,895.24 ns | 3,447.50 ns | 3,435.0 ns |  1.72 |    1.48 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,216.3 ns | 58,548.44 ns | 3,209.24 ns | 2,854.0 ns |  1.51 |    1.35 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   390.3 ns |  2,033.20 ns |   111.45 ns |   411.0 ns |  0.14 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,093.0 ns | 61,814.54 ns | 3,388.26 ns | 2,424.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
