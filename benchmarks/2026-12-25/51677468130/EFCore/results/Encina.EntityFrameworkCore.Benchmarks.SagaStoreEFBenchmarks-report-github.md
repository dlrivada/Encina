```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.01 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|----------:|------:|--------:|----------:|------------:|
| GetAsync           | 175.45 μs | 4.884 μs |  6.685 μs |  1.00 |    0.00 |  10.45 KB |        1.00 |
| AddAsync           |  76.21 μs | 0.861 μs |  1.149 μs |  0.43 |    0.02 |   3.18 KB |        0.30 |
| UpdateAsync        |  86.01 μs | 2.132 μs |  2.919 μs |  0.49 |    0.02 |   5.52 KB |        0.53 |
| GetStuckSagasAsync | 896.30 μs | 7.686 μs | 11.266 μs |  5.12 |    0.19 | 326.98 KB |       31.30 |
