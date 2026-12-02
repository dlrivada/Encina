```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.244 μs |  0.2933 μs | 0.0161 μs |  0.79 |    0.08 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.006 μs | 12.5423 μs | 0.6875 μs |  1.06 |    0.23 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.874 μs |  6.1989 μs | 0.3398 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
