```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NTRUNJ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                             | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| NoRetryAttribute_Baseline          | Job-NTRUNJ | 5              | Default     |   988.7 ns |  31.96 ns | 4.95 ns |  1.00 | 0.0191 |   1.64 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | Job-NTRUNJ | 5              | Default     |   994.5 ns |  31.11 ns | 8.08 ns |  1.01 | 0.0191 |   1.64 KB |        1.00 |
|                                    |            |                |             |            |           |         |       |        |           |             |
| NoRetryAttribute_Baseline          | ShortRun   | 3              | 1           | 1,010.0 ns | 102.31 ns | 5.61 ns |  1.00 | 0.0191 |   1.64 KB |        1.00 |
| WithRetryAttribute_NoActualRetries | ShortRun   | 3              | 1           |   992.3 ns |  23.05 ns | 1.26 ns |  0.98 | 0.0191 |   1.64 KB |        1.00 |
