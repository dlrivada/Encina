```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.666 ns |   0.1129 ns |  0.0062 ns |   0.75 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.544 ns |   0.6606 ns |  0.0362 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   782.283 ns | 147.5154 ns |  8.0858 ns | 103.69 |    1.02 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,109.538 ns | 252.3585 ns | 13.8326 ns | 147.07 |    1.70 | 0.0286 |     504 B |       12.60 |
