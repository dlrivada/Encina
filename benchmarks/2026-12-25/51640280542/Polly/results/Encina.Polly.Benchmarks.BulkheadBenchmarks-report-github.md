```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev     | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|-----------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,192.1 ns |     896.7 ns |   700.1 ns |  4,075.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  3,880.0 ns |     491.1 ns |   410.1 ns |  3,869.0 ns |  0.94 |    0.15 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    570.4 ns |     276.2 ns |   258.3 ns |    620.0 ns |  0.14 |    0.06 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  3,974.6 ns |   1,185.3 ns |   989.8 ns |  3,898.0 ns |  0.97 |    0.26 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  6,073.0 ns |   1,002.4 ns |   837.1 ns |  6,353.0 ns |  1.48 |    0.27 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |            |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,434.7 ns |  83,226.7 ns | 4,561.9 ns |  7,328.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,136.7 ns |  73,811.8 ns | 4,045.9 ns |  9,384.0 ns |  1.33 |    1.14 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    649.7 ns |   6,844.6 ns |   375.2 ns |    538.0 ns |  0.12 |    0.10 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 11,791.0 ns | 148,785.5 ns | 8,155.4 ns | 10,250.0 ns |  2.21 |    2.08 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           |  9,128.7 ns |  39,305.4 ns | 2,154.5 ns | 10,247.0 ns |  1.71 |    1.15 |    5448 B |        7.02 |
