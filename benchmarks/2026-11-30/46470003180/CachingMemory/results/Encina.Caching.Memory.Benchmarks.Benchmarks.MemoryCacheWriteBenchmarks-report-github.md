```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.52 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.240 μs | 0.2850 μs | 0.0156 μs |  0.78 |    0.09 | 0.0076 |      - |     784 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.070 μs | 3.8363 μs | 0.2103 μs |  1.07 |    0.13 | 0.0076 | 0.0038 |     720 B |        1.01 |
| SetAsync                      | 2.902 μs | 7.2170 μs | 0.3956 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     712 B |        1.00 |
