```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   186.5 ns |     32.92 ns |    27.49 ns |   191.0 ns |  0.09 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   308.5 ns |     78.84 ns |    69.89 ns |   320.0 ns |  0.15 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,153.9 ns |    237.60 ns |   185.50 ns | 2,218.0 ns |  1.03 |    0.12 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,197.1 ns |    303.27 ns |   253.25 ns | 2,203.0 ns |  1.05 |    0.15 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,934.5 ns |    107.91 ns |    90.11 ns | 1,933.0 ns |  0.93 |    0.09 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   272.2 ns |     23.84 ns |    18.61 ns |   275.5 ns |  0.13 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,099.1 ns |    199.07 ns |   166.23 ns | 2,113.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   537.7 ns |  1,004.79 ns |    55.08 ns |   511.0 ns |  0.17 |    0.09 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   284.0 ns |  2,213.96 ns |   121.35 ns |   241.0 ns |  0.09 |    0.06 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,807.3 ns | 66,764.41 ns | 3,659.58 ns | 3,275.0 ns |  1.50 |    1.35 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,831.7 ns | 43,141.56 ns | 2,364.73 ns | 4,497.0 ns |  1.82 |    1.19 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,570.0 ns | 58,422.00 ns | 3,202.31 ns | 3,355.0 ns |  1.42 |    1.22 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   400.7 ns |  1,286.19 ns |    70.50 ns |   401.0 ns |  0.12 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,476.3 ns | 60,710.56 ns | 3,327.75 ns | 3,154.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
