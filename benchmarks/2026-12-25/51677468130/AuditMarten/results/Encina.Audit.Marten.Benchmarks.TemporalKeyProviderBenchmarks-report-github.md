```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev     | Median      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|-----------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   133.18 ns |   1.741 ns |   2.606 ns |   133.01 ns |  0.93 |    0.02 |    2 | 0.0124 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    95.98 ns |   0.431 ns |   0.632 ns |    96.04 ns |  0.67 |    0.01 |    1 | 0.0063 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,699.96 ns |  20.592 ns |  27.490 ns | 2,719.80 ns | 18.79 |    0.27 |    4 | 0.0954 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,443.33 ns | 114.719 ns | 160.820 ns | 3,413.23 ns | 23.96 |    1.13 |    5 | 0.0305 | 0.0267 |     832 B |        2.48 |
| GetExistingKey         | 12          |   143.72 ns |   1.078 ns |   1.546 ns |   143.97 ns |  1.00 |    0.00 |    3 | 0.0134 |      - |     336 B |        1.00 |
