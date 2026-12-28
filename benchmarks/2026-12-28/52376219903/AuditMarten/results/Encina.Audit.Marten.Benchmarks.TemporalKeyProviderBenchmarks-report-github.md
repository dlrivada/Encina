```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   127.58 ns |    21.03 ns |  1.153 ns |  0.94 |    0.01 |    2 | 0.0124 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    96.53 ns |    48.64 ns |  2.666 ns |  0.71 |    0.02 |    1 | 0.0063 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,689.52 ns |   289.08 ns | 15.845 ns | 19.72 |    0.12 |    3 | 0.0954 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 3,062.59 ns | 1,187.06 ns | 65.067 ns | 22.45 |    0.42 |    3 | 0.0305 | 0.0267 |     832 B |        2.48 |
| GetExistingKey         | 12          |   136.42 ns |    10.32 ns |  0.565 ns |  1.00 |    0.00 |    2 | 0.0134 |      - |     336 B |        1.00 |
