```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   127.26 ns |   7.884 ns |  11.306 ns |  1.06 |    0.10 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    96.78 ns |   1.670 ns |   2.500 ns |  0.81 |    0.03 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,579.85 ns |  26.836 ns |  40.167 ns | 21.53 |    0.65 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,457.31 ns | 116.970 ns | 167.755 ns | 28.85 |    1.57 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   119.92 ns |   2.123 ns |   3.178 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
