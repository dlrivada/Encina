```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 185.16 μs | 306.83 μs | 16.818 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  74.52 μs |  22.41 μs |  1.229 μs |  0.40 |    0.03 |   3.18 KB |        0.30 |
| UpdateAsync        |  88.66 μs |  37.23 μs |  2.040 μs |  0.48 |    0.04 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 918.26 μs | 157.27 μs |  8.621 μs |  4.99 |    0.38 | 326.75 KB |       31.28 |
