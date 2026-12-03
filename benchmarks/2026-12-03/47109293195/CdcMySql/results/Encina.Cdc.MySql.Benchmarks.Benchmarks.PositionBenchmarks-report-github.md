```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.370 ns |   0.5537 ns | 0.0304 ns |   0.70 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.670 ns |   3.9331 ns | 0.2156 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   743.491 ns |  44.5370 ns | 2.4412 ns |  96.99 |    2.35 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,123.492 ns | 105.8125 ns | 5.7999 ns | 146.56 |    3.58 | 0.0286 |     504 B |       12.60 |
