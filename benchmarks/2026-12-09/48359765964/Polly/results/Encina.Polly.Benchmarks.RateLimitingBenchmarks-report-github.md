```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   187.6 ns |     40.07 ns |    33.46 ns |   171.0 ns |  0.10 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   257.2 ns |     54.34 ns |    45.37 ns |   260.0 ns |  0.13 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,344.8 ns |    331.45 ns |   276.77 ns | 2,313.0 ns |  1.20 |    0.18 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,221.6 ns |    260.16 ns |   217.25 ns | 2,203.0 ns |  1.13 |    0.16 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,042.2 ns |    319.61 ns |   249.53 ns | 2,133.0 ns |  1.04 |    0.16 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   262.0 ns |     67.19 ns |    56.11 ns |   261.0 ns |  0.13 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 1,979.3 ns |    222.80 ns |   197.50 ns | 2,043.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   424.0 ns |  2,077.46 ns |   113.87 ns |   390.0 ns |  0.14 |    0.08 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   431.0 ns |  2,211.93 ns |   121.24 ns |   451.0 ns |  0.14 |    0.09 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,017.0 ns | 62,670.70 ns | 3,435.19 ns | 3,475.0 ns |  1.68 |    1.43 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,426.7 ns | 63,791.76 ns | 3,496.64 ns | 2,865.0 ns |  1.48 |    1.38 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,346.7 ns | 61,869.69 ns | 3,391.29 ns | 3,065.0 ns |  1.45 |    1.34 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   414.0 ns |  3,678.59 ns |   201.64 ns |   471.0 ns |  0.14 |    0.10 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,286.3 ns | 60,987.03 ns | 3,342.91 ns | 2,884.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
