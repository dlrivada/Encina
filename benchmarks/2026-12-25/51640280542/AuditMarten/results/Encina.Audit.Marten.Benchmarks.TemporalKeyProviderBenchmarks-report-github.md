```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    69.86 ns |    14.08 ns |   0.772 ns |  0.87 |    0.04 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    54.76 ns |    13.57 ns |   0.744 ns |  0.69 |    0.03 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 1,649.33 ns |   243.21 ns |  13.331 ns | 20.66 |    0.91 |    3 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,478.25 ns | 3,690.27 ns | 202.276 ns | 31.04 |    2.57 |    4 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    79.99 ns |    74.86 ns |   4.104 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
