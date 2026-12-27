```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    91.31 ns |   1.103 ns |   1.582 ns |  0.93 |    0.02 |    2 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    66.25 ns |   0.734 ns |   1.099 ns |  0.67 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 1,924.29 ns |  21.412 ns |  32.048 ns | 19.55 |    0.42 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,354.04 ns | 134.764 ns | 193.274 ns | 34.08 |    1.99 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |    98.42 ns |   0.947 ns |   1.418 ns |  1.00 |    0.00 |    3 | 0.0200 |      - |     336 B |        1.00 |
