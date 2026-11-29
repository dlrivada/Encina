```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean         | Error     | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     3.983 ns | 0.0125 ns |  0.0175 ns |   0.50 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.954 ns | 0.1034 ns |  0.1548 ns |   1.00 |    0.03 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   760.738 ns | 4.6274 ns |  6.9260 ns |  95.67 |    2.03 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,182.953 ns | 7.5338 ns | 10.5614 ns | 148.77 |    3.14 | 0.0286 |     504 B |       12.60 |
