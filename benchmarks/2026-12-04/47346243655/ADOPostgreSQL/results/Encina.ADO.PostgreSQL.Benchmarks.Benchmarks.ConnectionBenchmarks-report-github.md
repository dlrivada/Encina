```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|---------:|------:|----------:|------------:|
| OpenAndClose | 98.34 μs | 9.215 μs | 0.505 μs |  1.00 |     898 B |        1.00 |
