```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.959 μs | 0.2576 μs | 0.0141 μs |  0.89 |    0.15 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.711 μs | 2.2304 μs | 0.1223 μs |  1.23 |    0.21 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.264 μs | 7.2944 μs | 0.3998 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
