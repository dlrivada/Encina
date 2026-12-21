```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.550 ns |  0.1513 ns | 0.0083 ns |  0.50 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   9.187 ns |  3.7495 ns | 0.2055 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 584.712 ns | 37.4312 ns | 2.0517 ns | 63.67 |    1.25 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 666.248 ns | 10.3101 ns | 0.5651 ns | 72.55 |    1.40 | 0.0057 |     504 B |       12.60 |
