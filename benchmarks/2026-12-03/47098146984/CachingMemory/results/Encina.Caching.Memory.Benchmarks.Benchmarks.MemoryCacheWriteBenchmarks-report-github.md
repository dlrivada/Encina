```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.77 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.692 μs |  0.4238 μs | 0.0232 μs |  0.68 |    0.07 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.711 μs | 11.1580 μs | 0.6116 μs |  1.09 |    0.24 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.517 μs |  4.8524 μs | 0.2660 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
