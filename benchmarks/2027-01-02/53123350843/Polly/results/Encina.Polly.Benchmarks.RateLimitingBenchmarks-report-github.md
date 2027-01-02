```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   447.0 ns |     81.41 ns |    67.98 ns |   431.0 ns |  0.14 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   485.1 ns |     78.95 ns |    69.98 ns |   456.0 ns |  0.15 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,556.6 ns |    164.64 ns |   137.48 ns | 3,527.0 ns |  1.10 |    0.08 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,642.2 ns |    182.20 ns |   152.15 ns | 3,667.0 ns |  1.12 |    0.08 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 3,393.2 ns |    232.97 ns |   194.54 ns | 3,326.0 ns |  1.05 |    0.09 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   517.4 ns |     80.12 ns |    71.03 ns |   501.5 ns |  0.16 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 3,257.8 ns |    259.38 ns |   216.59 ns | 3,195.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   761.3 ns |  3,299.05 ns |   180.83 ns |   711.0 ns |  0.16 |    0.08 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   925.3 ns |  7,046.76 ns |   386.26 ns |   852.0 ns |  0.19 |    0.12 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,215.0 ns | 62,905.06 ns | 3,448.04 ns | 4,890.0 ns |  1.27 |    0.91 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,322.0 ns | 59,816.04 ns | 3,278.72 ns | 5,180.0 ns |  1.29 |    0.90 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,831.3 ns | 67,430.42 ns | 3,696.09 ns | 3,958.0 ns |  1.19 |    0.92 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   564.3 ns |  1,695.13 ns |    92.92 ns |   591.0 ns |  0.12 |    0.06 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,218.7 ns | 67,352.96 ns | 3,691.84 ns | 5,310.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
