```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.494 ns | 0.0041 ns | 0.0057 ns | 2.492 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.825 ns | 0.0817 ns | 0.1224 ns | 4.902 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.255 ns | 0.0589 ns | 0.0882 ns | 6.283 ns |  1.30 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.278 ns | 0.1069 ns | 0.1601 ns | 6.272 ns |  1.30 |    0.05 | 0.0019 |      32 B |        1.33 |
