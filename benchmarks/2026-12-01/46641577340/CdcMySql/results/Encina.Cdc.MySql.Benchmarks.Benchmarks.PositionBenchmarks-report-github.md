```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.352 ns |  0.0603 ns | 0.0033 ns |   0.69 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.780 ns |  0.8075 ns | 0.0443 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   750.128 ns | 83.7953 ns | 4.5931 ns |  96.42 |    0.70 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,062.944 ns | 41.0863 ns | 2.2521 ns | 136.63 |    0.72 | 0.0286 |     504 B |       12.60 |
