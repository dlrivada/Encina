```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.090 μs | 0.4978 μs | 0.0273 μs |  0.77 |    0.03 | 0.0114 |      - |   1.13 KB |        1.07 |
| RemoveByTagAsync              | 5.723 μs | 7.6861 μs | 0.4213 μs |  2.11 |    0.16 | 0.0229 | 0.0153 |   2.39 KB |        2.27 |
| SetAsync                      | 2.718 μs | 2.2966 μs | 0.1259 μs |  1.00 |    0.00 | 0.0114 | 0.0076 |   1.05 KB |        1.00 |
| SetWithSlidingExpirationAsync | 2.545 μs | 4.2073 μs | 0.2306 μs |  0.94 |    0.08 | 0.0114 | 0.0076 |   1.06 KB |        1.01 |
