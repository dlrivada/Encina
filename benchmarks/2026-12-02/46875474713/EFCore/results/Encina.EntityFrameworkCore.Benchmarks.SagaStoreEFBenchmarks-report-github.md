```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| GetAsync           | 144.01 μs | 276.14 μs | 15.14 μs |  1.00 |    0.00 |  10.52 KB |        1.00 |
| AddAsync           |  51.67 μs | 372.13 μs | 20.40 μs |  0.36 |    0.13 |    3.2 KB |        0.30 |
| UpdateAsync        |  60.60 μs | 309.25 μs | 16.95 μs |  0.42 |    0.11 |   5.52 KB |        0.52 |
| GetStuckSagasAsync | 842.33 μs | 786.17 μs | 43.09 μs |  5.89 |    0.57 | 328.38 KB |       31.20 |
