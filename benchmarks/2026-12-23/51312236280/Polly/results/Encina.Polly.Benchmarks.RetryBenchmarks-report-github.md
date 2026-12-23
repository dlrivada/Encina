```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NTRUNJ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                             | Job        | IterationCount | LaunchCount | Mean       | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------------- |----------- |--------------- |------------ |-----------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| NoRetryAttribute_Baseline          | Job-NTRUNJ | 5              | Default     |   992.9 ns |     8.28 ns |  2.15 ns |  1.00 |    0.00 | 0.0191 |   1.66 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | Job-NTRUNJ | 5              | Default     |   936.5 ns |     3.51 ns |  0.91 ns |  0.94 |    0.00 | 0.0200 |   1.66 KB |        1.00 |
|                                    |            |                |             |            |             |          |       |         |        |           |             |
| NoRetryAttribute_Baseline          | ShortRun   | 3              | 1           |   985.2 ns | 1,027.48 ns | 56.32 ns |  1.00 |    0.00 | 0.0191 |   1.66 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | ShortRun   | 3              | 1           | 1,081.2 ns |   709.79 ns | 38.91 ns |  1.10 |    0.06 | 0.0191 |   1.66 KB |        1.00 |
