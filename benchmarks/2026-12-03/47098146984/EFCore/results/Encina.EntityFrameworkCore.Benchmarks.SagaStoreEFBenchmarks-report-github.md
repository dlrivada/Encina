```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |------------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           |   139.52 μs |  75.33 μs | 4.129 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |    54.42 μs |  21.84 μs | 1.197 μs |  0.39 |    0.01 |    3.2 KB |        0.30 |
| UpdateAsync        |    76.00 μs | 154.52 μs | 8.470 μs |  0.55 |    0.05 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 1,248.23 μs | 167.14 μs | 9.161 μs |  8.95 |    0.24 | 328.38 KB |       31.20 |
