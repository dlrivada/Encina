```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   109.38 ns |     43.53 ns |    36.35 ns |   100.00 ns |  0.16 |    0.06 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   103.42 ns |     38.47 ns |    30.03 ns |   110.00 ns |  0.15 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   904.54 ns |    129.39 ns |   108.04 ns |   872.00 ns |  1.34 |    0.25 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |   864.69 ns |    141.18 ns |   117.89 ns |   832.00 ns |  1.28 |    0.25 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   770.31 ns |    147.15 ns |   122.87 ns |   752.00 ns |  1.14 |    0.24 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    69.31 ns |     17.88 ns |    14.93 ns |    70.00 ns |  0.10 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   689.33 ns |    135.31 ns |   105.64 ns |   681.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   223.33 ns |  3,443.83 ns |   188.77 ns |   180.00 ns |  0.10 |    0.13 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   307.33 ns |  2,957.53 ns |   162.11 ns |   281.00 ns |  0.14 |    0.14 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,008.00 ns | 43,217.59 ns | 2,368.90 ns | 2,444.00 ns |  1.41 |    1.63 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 3,589.00 ns | 50,936.88 ns | 2,792.02 ns | 3,726.00 ns |  1.68 |    1.93 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,172.67 ns | 46,197.29 ns | 2,532.23 ns | 3,065.00 ns |  1.95 |    2.00 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   494.00 ns |  7,898.44 ns |   432.94 ns |   441.00 ns |  0.23 |    0.28 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,615.33 ns | 48,814.86 ns | 2,675.71 ns | 3,405.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
