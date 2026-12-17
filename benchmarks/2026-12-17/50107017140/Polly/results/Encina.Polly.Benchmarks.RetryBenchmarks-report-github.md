```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NTRUNJ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                             | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| NoRetryAttribute_Baseline          | Job-NTRUNJ | 5              | Default     | 1,028.1 ns |  19.95 ns |  5.18 ns |  1.00 | 0.0191 |   1.66 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | Job-NTRUNJ | 5              | Default     |   968.2 ns |   8.02 ns |  2.08 ns |  0.94 | 0.0191 |   1.66 KB |        1.00 |
|                                    |            |                |             |            |           |          |       |        |           |             |
| NoRetryAttribute_Baseline          | ShortRun   | 3              | 1           |   998.6 ns |  61.41 ns |  3.37 ns |  1.00 | 0.0191 |   1.66 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | ShortRun   | 3              | 1           |   979.1 ns | 207.69 ns | 11.38 ns |  0.98 | 0.0191 |   1.66 KB |        1.00 |
